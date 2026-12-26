"""Offline tests. No real Meshy API calls or credits are used."""
from contextlib import redirect_stdout
import io
import json
from pathlib import Path
import tempfile
import threading
import unittest
from unittest.mock import patch
from urllib.error import HTTPError, URLError

from PIL import Image

import meshy_batch as m
import unity_assets as u


class BatchTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.input = self.root / "input"
        self.input.mkdir()
        config = m.read_json(Path(__file__).with_name("config.json"))
        config.update(input_dir="input", output_dir="output", state_file="state/batch.json", poll_seconds=1)
        config["assets"] = {}
        config.pop("selected_assets", None)
        self.path = self.root / "config.json"
        m.write_json(self.path, config)
        self.cfg = m.load_config(self.path)
        self.state = m.State(self.cfg["state_file"])

    def image(self, name="rock.png"):
        path = self.input / name
        path.parent.mkdir(parents=True, exist_ok=True)
        Image.new("RGB", (32, 32), (100, 140, 80)).save(path)
        return path

    def quiet_main(self, command):
        with redirect_stdout(io.StringIO()):
            return m.main([command, "--config", str(self.path)])

    def test_scan_single_multi_and_price(self):
        self.image()
        self.image("Tree/00-front.png")
        self.image("Tree/01-back.png")
        assets = {a["name"]: a for a in m.scan(self.cfg)}
        self.assertEqual(assets["rock"]["payload"]["ai_model"], "meshy-t2.5")
        self.assertFalse(assets["rock"]["payload"]["should_remesh"])
        self.assertEqual(assets["rock"]["credits"], 15)
        self.assertEqual(assets["Tree"]["payload"]["ai_model"], "meshy-7.5")
        self.assertTrue(assets["Tree"]["payload"]["should_remesh"])
        self.assertEqual(assets["Tree"]["credits"], 30)

    def test_overrides_and_order(self):
        self.image("Tree/a.png")
        self.image("Tree/b.png")
        self.cfg["assets"]["Tree"] = dict(category="vegetation", target_polycount=1500,
                                           views=["b.png", "a.png"], textures={"resolution": "8k"})
        asset = m.scan(self.cfg)[0]
        self.assertEqual(asset["images"][0].name, "b.png")
        self.assertEqual(asset["payload"]["target_polycount"], 1500)
        self.assertEqual(asset["credits"], 35)

    def test_collections_create_one_asset_per_image_with_unique_names(self):
        for collection in ("Order", "Chaos"):
            for i in range(5):
                self.image(f"{collection}/Piece{i}.png")
        self.cfg["collection_folders"] = ["order", "chaos"]
        assets = m.scan(self.cfg)
        self.assertEqual(len(assets), 10)
        self.assertEqual({a["name"] for a in assets},
                         {f"{group}_Piece{i}" for group in ("Order", "Chaos") for i in range(5)})
        self.assertTrue(all(len(a["images"]) == 1 and a["endpoint"] == "image-to-3d" for a in assets))
        self.assertEqual(sum(a["credits"] for a in assets), 150)

    def test_collection_still_supports_nested_multiangle_assets(self):
        self.image("Order/Tree/front.png")
        self.image("Order/Tree/back.png")
        self.cfg["collection_folders"] = ["Order"]
        self.cfg["assets"] = {"Order_Tree": {"views": ["front.png", "back.png"]}}
        asset = m.scan(self.cfg)[0]
        self.assertEqual(asset["name"], "Order_Tree")
        self.assertEqual(asset["endpoint"], "multi-image-to-3d")
        self.assertEqual(asset["images"][0].name, "front.png")

    def test_collection_names_do_not_allow_paths_or_duplicates(self):
        for value in (["../outside"], ["Order", "order"], "Order"):
            config = m.read_json(self.path)
            config["collection_folders"] = value
            m.write_json(self.path, config)
            with self.assertRaises(m.PipelineError):
                m.load_config(self.path)

    def test_collection_and_root_name_collision_stops_before_spending(self):
        self.image("Order/Banner.png")
        self.image("Order_Banner.png")
        self.cfg["collection_folders"] = ["Order"]
        with self.assertRaisesRegex(m.PipelineError, "Duplicate asset name"):
            m.scan(self.cfg)

    def test_unknown_selection_blocks_before_network(self):
        self.image()
        config = m.read_json(self.path)
        config["selected_assets"] = ["missing"]
        m.write_json(self.path, config)
        with patch.object(m.Client, "request", side_effect=AssertionError("network")):
            with self.assertRaisesRegex(m.PipelineError, "not found"):
                self.quiet_main("run")

    def test_config_pilot_excludes_unapproved_assets(self):
        self.image("Order/Bank.png")
        self.image("Order/Garden_Tree.png")
        self.image("Chaos/Banner.png")
        config = m.read_json(self.path)
        config.update(collection_folders=["Order", "Chaos"], selected_assets=["Order_Bank", "Order_Garden_Tree"])
        m.write_json(self.path, config)
        calls = []

        def process(asset, cfg, state, client, stop):
            calls.append(asset["name"])
            return True

        with patch.dict(m.os.environ, {"MESHY_API_KEY": "test-secret"}), \
                patch("builtins.input", return_value="GENERATE 30 CREDITS"), patch.object(m, "process", process):
            self.assertEqual(self.quiet_main("run"), 0)
        self.assertEqual(set(calls), {"Order_Bank", "Order_Garden_Tree"})

    def test_all_assets_flag_still_enforces_budget(self):
        self.image("Order/Bank.png")
        self.image("Chaos/Banner.png")
        config = m.read_json(self.path)
        config.update(collection_folders=["Order", "Chaos"], selected_assets=["Order_Bank"], max_credits=15)
        m.write_json(self.path, config)
        with redirect_stdout(io.StringIO()), patch.object(m.Client, "request", side_effect=AssertionError("network")):
            with self.assertRaisesRegex(m.PipelineError, "budget exceeded"):
                m.main(["run", "--all", "--config", str(self.path)])

    def test_duplicate_names_and_too_many_views(self):
        self.image()
        self.image("rock/one.png")
        with self.assertRaises(m.PipelineError):
            m.scan(self.cfg)
        (self.input / "rock.png").unlink()
        for i in range(4):
            self.image(f"rock/view{i}.png")
        with self.assertRaises(m.PipelineError):
            m.scan(self.cfg)

    def test_corrupt_and_small_images(self):
        path = self.input / "bad.png"
        path.write_bytes(b"not an image")
        with self.assertRaises(OSError):
            m.scan(self.cfg)
        Image.new("RGB", (16, 16)).save(path)
        with self.assertRaises(m.PipelineError):
            m.scan(self.cfg)

    def test_polygon_limits(self):
        self.image()
        for count in (99, 30001, True):
            self.cfg["assets"]["rock"] = {"target_polycount": count}
            with self.assertRaises(m.PipelineError):
                m.scan(self.cfg)

    def test_plan_never_contacts_api(self):
        self.image()
        with patch.object(m.Client, "request", side_effect=AssertionError("network")):
            self.assertEqual(self.quiet_main("plan"), 0)
        self.assertFalse(self.cfg["state_file"].exists())

    def test_decline_never_submits(self):
        self.image()
        with patch.dict(m.os.environ, {"MESHY_API_KEY": "test-secret"}), patch("builtins.input", return_value="no"), \
                patch.object(m.Client, "request", side_effect=AssertionError("network")):
            self.assertEqual(self.quiet_main("run"), 0)
        self.assertFalse(self.cfg["state_file"].exists())

    def test_budget_before_confirmation_or_network(self):
        self.image()
        config = m.read_json(self.path)
        config["max_credits"] = 10
        m.write_json(self.path, config)
        with patch("builtins.input", side_effect=AssertionError("asked")), \
                patch.object(m.Client, "request", side_effect=AssertionError("network")):
            with self.assertRaises(m.PipelineError):
                self.quiet_main("run")

    def test_unknown_submission_blocks_retry(self):
        self.image()
        asset = m.scan(self.cfg)[0]
        client = m.Client("test-secret", 5)
        with patch.object(client, "request", side_effect=m.PipelineError("Connection lost")), redirect_stdout(io.StringIO()):
            self.assertFalse(m.process(asset, self.cfg, self.state, client, threading.Event()))
            new, pending, blocked, cost = m.plan([asset], self.cfg, self.state)
        self.assertEqual((len(new), len(pending), len(blocked), cost), (0, 0, 1, 0))
        self.assertEqual(self.state.committed(), 15)
        self.assertNotIn("test-secret", self.cfg["state_file"].read_text())

    def test_resume_does_not_post(self):
        self.image()
        asset = m.scan(self.cfg)[0]
        self.state.update("rock", task_id="saved-id", fingerprint=asset["fingerprint"], credits=15, status="IN_PROGRESS")
        task = dict(id="saved-id", status="SUCCEEDED", progress=100, consumed_credits=15)
        with patch.dict(m.os.environ, {"MESHY_API_KEY": "test-secret"}), \
                patch.object(m.Client, "request", return_value=(task, 0)) as request, \
                patch.object(m, "publish") as publish:
            self.assertEqual(self.quiet_main("resume"), 0)
        self.assertEqual(request.call_args.args[0], "GET")
        self.assertEqual(request.call_count, 1)
        publish.assert_called_once()

    def test_approved_run_and_rerun_skip_end_to_end(self):
        self.image()
        calls = []

        def request(client, method, route, payload=None):
            calls.append(method)
            if method == "POST":
                self.assertTrue(payload["image_url"].startswith("data:image/png;base64,"))
                self.assertEqual(payload["target_formats"], ["fbx"])
                return {"id": "test-task", "status": "PENDING"}, 0
            return dict(id="test-task", status="SUCCEEDED", output=dict(
                model_urls={"fbx": "https://example.invalid/model.fbx"},
                texture_urls=[{"base_color": "https://example.invalid/color.png"}])), 0

        def fake_download(url, path):
            if path.suffix == ".fbx":
                path.write_text('Material: 1, "Material::Paint", "" {}')
            else:
                Image.new("RGB", (32, 32)).save(path)

        with patch.dict(m.os.environ, {"MESHY_API_KEY": "test-secret"}), \
                patch("builtins.input", return_value="GENERATE 15 CREDITS"), \
                patch.object(m.Client, "request", request), patch.object(m, "download", fake_download):
            self.assertEqual(self.quiet_main("run"), 0)
        self.assertEqual(calls, ["POST", "GET"])
        with patch.object(m.Client, "request", side_effect=AssertionError("network")):
            self.assertEqual(self.quiet_main("run"), 0)
        self.assertEqual(m.State(self.cfg["state_file"]).committed(), 15)

    def test_existing_reservations_count_toward_budget(self):
        self.image()
        self.state.update("old-removed-input", credits=self.cfg["max_credits"] - 10, status="complete")
        with self.assertRaises(m.PipelineError):
            self.quiet_main("run")

    def test_skip_receipt_and_detect_changed_input(self):
        path = self.image()
        asset = m.scan(self.cfg)[0]
        folder = self.cfg["output_dir"] / "rock"
        folder.mkdir(parents=True)
        model = folder / "rock.fbx"
        model.write_bytes(b"fixture")
        m.write_json(folder / "meshy-receipt.json", {"fingerprint": asset["fingerprint"], "files": {model.name: m.digest(model)}})
        with redirect_stdout(io.StringIO()):
            self.assertEqual(m.plan([asset], self.cfg, self.state)[0], [])
        Image.new("RGB", (32, 32), (0, 0, 0)).save(path)
        with self.assertRaises(m.PipelineError):
            m.completed(folder, m.scan(self.cfg)[0]["fingerprint"])

    def test_post_does_not_retry_5xx_or_timeout(self):
        for error in (HTTPError(m.API, 500, "error", {}, None), URLError("timeout")):
            client = m.Client("secret", 5)
            with patch.object(client.opener, "open", side_effect=error) as request:
                with self.assertRaises(m.PipelineError):
                    client.request("POST", "image-to-3d", {})
                self.assertEqual(request.call_count, 1)

    def test_429_retries_rejected_post(self):
        client = m.Client("secret", 5)
        response = unittest.mock.MagicMock()
        response.__enter__.return_value = response
        response.read.return_value = b'{"id":"known","status":"PENDING"}'
        response.headers = {"Retry-After": "5"}
        with patch.object(client.opener, "open", side_effect=[HTTPError(m.API, 429, "limit", {"Retry-After": "2"}, None), response]), \
                patch.object(m.time, "sleep") as sleep:
            task, delay = client.request("POST", "image-to-3d", {})
        self.assertEqual(task["id"], "known")
        self.assertEqual(delay, 5)
        sleep.assert_any_call(2)

    def test_publish_maps_materials_and_receipt(self):
        self.image()
        asset = m.scan(self.cfg)[0]
        task = dict(id="saved", consumed_credits=15, output=dict(
            model_urls={"fbx": "https://example.invalid/model.fbx"},
            texture_urls=[{"base_color": "https://example.invalid/color.png", "roughness": "https://example.invalid/rough.png"}],
            face_count=2000))

        def fake_download(url, path):
            if path.suffix == ".fbx":
                path.write_text('Material: 123, "Material::Paint", "" {}')
            else:
                Image.new("RGB", (32, 32), (100, 100, 100)).save(path)

        stage = self.root / "stage"
        with patch.object(m, "download", side_effect=fake_download):
            m.publish(asset, task, self.cfg, stage)
        folder = self.cfg["output_dir"] / "rock"
        self.assertTrue(m.completed(folder, asset["fingerprint"]))
        meta = (folder / "rock.fbx.meta").read_text()
        self.assertIn('name: "Paint"', meta)
        self.assertIn(u.guid("rock/material_0.mat"), meta)
        with Image.open(folder / "texture_0_unity_metallic_smoothness.png") as packed:
            self.assertEqual(packed.getpixel((0, 0)), (0, 0, 0, 155))
        # Unity rewrites importer metadata; this must not invalidate the download receipt.
        (folder / "rock.fbx.meta").write_text("Unity normalized metadata")
        self.assertTrue(m.completed(folder, asset["fingerprint"]))
        (folder / "material_0.mat").write_text("Unity normalized or artist edited material")
        self.assertTrue(m.completed(folder, asset["fingerprint"]))
        self.assertIn("platformSettings:", (folder / "texture_0_base_color.png.meta").read_text())
        self.assertIn("buildTarget: DefaultTexturePlatform", (folder / "texture_0_base_color.png.meta").read_text())
        (folder / "material_0.mat").unlink()
        self.assertFalse(m.completed(folder, asset["fingerprint"]))

    def test_older_receipt_allows_unity_material_reserialization(self):
        folder = self.root / "old"
        folder.mkdir()
        model = folder / "model.fbx"
        model.write_bytes(b"original model")
        mat = folder / "material_0.mat"
        mat.write_text("original material")
        m.write_json(folder / "meshy-receipt.json", {"fingerprint": "same", "files": {
            "model.fbx": m.digest(model), "material_0.mat": m.digest(mat)}})
        mat.write_text("Unity reserialized this editable material")
        self.assertTrue(m.completed(folder, "same"))
        model.write_bytes(b"modified model")
        self.assertFalse(m.completed(folder, "same"))

    def test_material_multiset_requires_explicit_mapping(self):
        folder = self.root / "fixture"
        folder.mkdir()
        (folder / "model.fbx").write_text('Material: 1, "Material::A", "" {}\nMaterial: 2, "Material::B", "" {}')
        with self.assertRaisesRegex(ValueError, "material_texture_sets"):
            u.prepare(folder, "model", [{}, {}], "a" * 32, {})

    def test_single_process_lock(self):
        with m.batch_lock(self.cfg["state_file"]):
            with self.assertRaises(m.PipelineError):
                with m.batch_lock(self.cfg["state_file"]):
                    pass


if __name__ == "__main__":
    unittest.main()
