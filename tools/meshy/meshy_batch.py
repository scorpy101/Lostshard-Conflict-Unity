"""Meshy v2 batch generation. Default command is an offline plan; never auto-approve."""
from __future__ import annotations

import argparse
import base64
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
import threading
import time
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlparse
from urllib.request import HTTPRedirectHandler, Request, build_opener, urlopen

from PIL import Image

import unity_assets

API = "https://api.meshy.ai/openapi/v2/"
EXTENSIONS = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp"}
TERMINAL = {"FAILED", "CANCELED"}


class PipelineError(Exception):
    pass


def read_json(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def write_json(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_name(path.name + ".tmp")
    with temp.open("w", encoding="utf-8") as f:
        json.dump(value, f, indent=2, ensure_ascii=False)
        f.write("\n")
        f.flush()
        os.fsync(f.fileno())
    temp.replace(path)


def digest(path):
    with Path(path).open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def positive_int(value, name, maximum=None):
    if type(value) is not int or value < 1 or (maximum and value > maximum):
        raise PipelineError(f"{name} must be an integer from 1 to {maximum or 'unlimited'}")
    return value


def load_config(path):
    cfg = read_json(path)
    for key in ("input_dir", "output_dir", "state_file"):
        cfg[key] = (path.parent / cfg[key]).resolve()
    inp, out = cfg["input_dir"], cfg["output_dir"]
    if inp == out or inp in out.parents or out in inp.parents:
        raise PipelineError("Input and output directories must be separate, not nested.")
    for key, limit in (("concurrency", 10), ("requests_per_second", 20),
                       ("max_credits", None), ("poll_seconds", None),
                       ("task_timeout_minutes", None)):
        positive_int(cfg[key], key, limit)
    if cfg["default_category"] not in cfg["categories"]:
        raise PipelineError("Unknown default_category")
    collections = cfg.get("collection_folders", [])
    if (not isinstance(collections, list) or
            any(not isinstance(name, str) or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9 _-]{0,39}", name)
                or name.endswith(" ") for name in collections) or
            len({name.casefold() for name in collections}) != len(collections)):
        raise PipelineError("collection_folders must list unique simple folder names.")
    if cfg["unity"]["enabled"] and not re.fullmatch(r"[a-fA-F0-9]{32}", cfg["unity"]["urp_lit_shader_guid"]):
        raise PipelineError("Invalid URP shader GUID")
    return cfg


def validate_image(path):
    if path.is_symlink() or path.stat().st_size > 20 * 1024 * 1024:
        raise PipelineError(f"Image is a symlink or exceeds Meshy's 20MB limit: {path.name}")
    with Image.open(path) as image:
        if image.format not in {"PNG", "JPEG", "WEBP"}:
            raise PipelineError(f"Unsupported image encoding: {path.name}")
        w, h = image.size
        if min(w, h) < 32 or w * h > 178956970:
            raise PipelineError(f"Image dimensions outside Meshy's limits: {path.name}")
        image.verify()


def scan(cfg):
    root = cfg["input_dir"]
    if not root.is_dir():
        raise PipelineError(f"Create the input directory: {root}")
    assets, names, sources = [], set(), []
    collections = {name.casefold() for name in cfg.get("collection_folders", [])}
    for source in sorted(root.iterdir(), key=lambda p: p.name.casefold()):
        if source.name.startswith("."):
            continue
        if source.is_symlink():
            raise PipelineError(f"Symlinks are not supported: {source.name}")
        if source.name.casefold() in collections:
            if not source.is_dir():
                raise PipelineError(f"Configured collection is not a directory: {source.name}")
            sources.extend((child, source.name + "_")
                           for child in sorted(source.iterdir(), key=lambda p: p.name.casefold()))
        else:
            sources.append((source, ""))
    for source, prefix in sources:
        if source.name.startswith("."):
            continue
        if source.is_symlink():
            raise PipelineError(f"Symlinks are not supported: {source.name}")
        if source.is_file() and source.suffix.lower() in EXTENSIONS:
            name, images = source.stem, [source]
        elif source.is_dir():
            if any(p.is_dir() for p in source.iterdir()):
                raise PipelineError(f"Use only one folder level for views: {source.name}")
            name = source.name
            images = sorted((p for p in source.iterdir() if p.suffix.lower() in EXTENSIONS),
                            key=lambda p: p.name.casefold())
            if not images:
                continue
        else:
            continue
        name = prefix + name
        if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9 _-]{0,79}", name) or name.endswith(" "):
            raise PipelineError(f"Use a simple asset name (letters, digits, spaces, _ or -): {name}")
        if name.upper() in {"CON", "PRN", "AUX", "NUL", *[f"{p}{n}" for p in ("COM", "LPT") for n in range(1, 10)]}:
            raise PipelineError(f"Reserved Windows filename: {name}")
        if name.casefold() in names:
            raise PipelineError(f"Duplicate asset name (including image/folder collisions): {name}")
        names.add(name.casefold())
        if len(images) > 4:
            raise PipelineError(f"{name}: Meshy accepts at most four reference angles.")
        override = cfg.get("assets", {}).get(name, {})
        category = override.get("category", cfg["default_category"])
        if category not in cfg["categories"]:
            raise PipelineError(f"{name}: unknown category {category}")
        settings = {**cfg["categories"][category], **override}
        if "views" in settings:
            ordered = settings["views"]
            if len(ordered) != len(images) or set(ordered) != {p.name for p in images}:
                raise PipelineError(f"{name}: views must list every image filename exactly once.")
            images = [source / filename for filename in ordered]
        for image in images:
            validate_image(image)
        multi = len(images) > 1
        poly = positive_int(settings["target_polycount"], f"{name} target_polycount", 300000 if multi else 30000)
        if poly < 100:
            raise PipelineError(f"{name}: target_polycount must be at least 100")
        texture = {**cfg["textures"], **settings.get("textures", {})}
        if texture["resolution"] not in {"2k", "4k", "8k"} or type(texture["enable_pbr"]) is not bool:
            raise PipelineError(f"{name}: invalid texture resolution or enable_pbr")
        if not isinstance(texture["prompt"], str) or not 1 <= len(texture["prompt"]) <= 800:
            raise PipelineError(f"{name}: texture prompt must contain 1–800 characters")
        payload = dict(ai_model="meshy-7.5" if multi else "meshy-t2.5",
                       should_texture=True, texture_model="meshy-7",
                       texture_resolution=texture["resolution"], texture_prompt=texture["prompt"],
                       enable_pbr=texture["enable_pbr"], target_polycount=poly,
                       topology="triangle", target_formats=["fbx"], should_remesh=multi)
        hashes = [{"name": p.name, "sha256": digest(p)} for p in images]
        fingerprint = hashlib.sha256(json.dumps({"images": hashes, "payload": payload}, sort_keys=True).encode()).hexdigest()
        assets.append(dict(name=name, images=images, hashes=hashes, fingerprint=fingerprint,
                           payload=payload, endpoint="multi-image-to-3d" if multi else "image-to-3d",
                           credits=(30 if multi else 15) + (5 if texture["resolution"] == "8k" else 0),
                           material_texture_sets=settings.get("material_texture_sets", {})))
    unknown = set(cfg.get("assets", {})) - {a["name"] for a in assets}
    if unknown:
        print("Note: config entries without input: " + ", ".join(sorted(unknown)))
    return assets


@contextmanager
def batch_lock(path):
    """OS lock releases on process exit, including crashes; file itself may remain."""
    path = Path(str(path) + ".lock")
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("a+b") as f:
        f.seek(0, 2)
        if f.tell() == 0:
            f.write(b"0")
            f.flush()
        f.seek(0)
        try:
            if os.name == "nt":
                import msvcrt
                msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            raise PipelineError("Another process is using this batch state.") from None
        try:
            yield
        finally:
            f.seek(0)
            if os.name == "nt":
                msvcrt.locking(f.fileno(), msvcrt.LK_UNLCK, 1)
            else:
                fcntl.flock(f, fcntl.LOCK_UN)


class State:
    def __init__(self, path):
        self.path, self.lock = path, threading.Lock()
        self.data = read_json(path) if path.exists() else {"version": 1, "assets": {}}
        if self.data.get("version") != 1:
            raise PipelineError("Unsupported state version")

    def entry(self, name):
        with self.lock:
            return dict(self.data["assets"].get(name, {}))

    def update(self, name, **fields):
        with self.lock:
            self.data["assets"].setdefault(name, {}).update(fields)
            write_json(self.path, self.data)

    def committed(self):
        # Deliberately never assume a refund or reclaim an uncertain reservation.
        return sum(e.get("credits", 0) for e in self.data["assets"].values())


def completed(folder, fingerprint):
    receipt = folder / "meshy-receipt.json"
    if not receipt.exists():
        return False
    data = read_json(receipt)
    if data["fingerprint"] != fingerprint:
        raise PipelineError(f"{folder.name}: references/settings changed; use a new asset name to preserve the existing asset.")
    # Unity reserializes imported .mat files, and artists should be able to edit them.
    # Older receipts included those files: require presence but allow authored changes.
    return bool(data.get("files")) and all(
        (folder / name).is_file() and (Path(name).suffix == ".mat" or digest(folder / name) == sha)
        for name, sha in data["files"].items()) and all(
            (folder / name).is_file() for name in data.get("editable_files", []))


def select_assets(assets, names):
    if names is None:
        return assets
    if (not isinstance(names, list) or not names or
            any(not isinstance(name, str) for name in names) or len(set(names)) != len(names)):
        raise PipelineError("selected_assets/--only must list distinct asset names.")
    unknown = set(names) - {asset["name"] for asset in assets}
    if unknown:
        raise PipelineError("Selected assets not found: " + ", ".join(sorted(unknown)))
    return [asset for asset in assets if asset["name"] in names]


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None  # Never forward the API bearer token to a redirect target.


class Client:
    def __init__(self, key, rps):
        self.key, self.interval = key, 1 / rps
        self.lock, self.next_request = threading.Lock(), 0
        self.opener = build_opener(NoRedirect())

    def pace(self):
        with self.lock:
            delay = self.next_request - time.monotonic()
            if delay > 0:
                time.sleep(delay)
            self.next_request = time.monotonic() + self.interval

    def request(self, method, route, payload=None):
        raw = json.dumps(payload).encode() if payload is not None else None
        for attempt in range(8):
            self.pace()
            req = Request(API + route, data=raw, method=method,
                          headers={"Authorization": f"Bearer {self.key}", "Content-Type": "application/json"})
            try:
                with self.opener.open(req, timeout=90) as response:
                    result = json.load(response)
                    return result, float(response.headers.get("Retry-After", 5))
            except HTTPError as error:
                # 429 explicitly rejects creation; a 5xx POST might have created a task.
                retry = error.code == 429 or (method == "GET" and error.code >= 500)
                if retry and attempt < 7:
                    time.sleep(max(float(error.headers.get("Retry-After", 0)), min(2 ** attempt, 30)))
                    continue
                if method == "POST" and 400 <= error.code < 500:
                    raise Rejected(f"Meshy rejected submission (HTTP {error.code}); no automatic resubmission.") from None
                raise PipelineError(f"Meshy {method} failed (HTTP {error.code}).") from None
            except (URLError, TimeoutError, OSError):
                if method == "GET" and attempt < 7:
                    time.sleep(min(2 ** attempt, 30))
                    continue
                raise PipelineError(f"Meshy {method} connection failed.") from None
        raise PipelineError("Retry limit reached")


class Rejected(PipelineError):
    pass


def download(url, path):
    if urlparse(url).scheme != "https":
        raise PipelineError("Meshy download URL must use HTTPS")
    # Separate unauthenticated request: do not send the API key to storage/CDN hosts.
    for attempt in range(4):
        try:
            with urlopen(url, timeout=120) as response, path.open("wb") as f:
                shutil.copyfileobj(response, f)
            if not path.stat().st_size:
                raise PipelineError("Meshy returned an empty file")
            return
        except (URLError, TimeoutError, OSError):
            if attempt == 3:
                raise PipelineError(f"Download failed for {path.name}; resume to retry without generation.") from None
            time.sleep(2 ** attempt)


def publish(asset, task, cfg, stage):
    output = task.get("output") or {}
    fbx = output.get("model_urls", {}).get("fbx")
    sets = output.get("texture_urls") or []
    if not fbx or not sets or any(not s.get("base_color") for s in sets):
        raise PipelineError("Successful task lacks FBX or base-color maps; no paid retry will be made.")
    stage.mkdir(parents=True, exist_ok=True)
    download(fbx, stage / (asset["name"] + ".fbx"))
    maps = []
    for i, texture_set in enumerate(sets):
        local = {}
        for kind in ("base_color", "metallic", "roughness", "normal", "metallic_roughness", "emission"):
            url = texture_set.get(kind)
            if not url:
                continue
            extension = Path(urlparse(url).path).suffix.lower()
            if extension not in EXTENSIONS:
                raise PipelineError(f"Unexpected texture format: {extension}")
            path = stage / f"texture_{i}_{kind}{extension}"
            download(url, path)
            with Image.open(path) as image:
                image.verify()
            local[kind] = path.name
        maps.append(local)
    if cfg["unity"]["enabled"]:
        try:
            unity_assets.prepare(stage, asset["name"], maps, cfg["unity"]["urp_lit_shader_guid"],
                                 asset["material_texture_sets"])
        except ValueError as error:
            raise PipelineError(str(error)) from None
    receipt = dict(fingerprint=asset["fingerprint"], task_id=task["id"],
                   estimated_credits=asset["credits"], consumed_credits=task.get("consumed_credits"),
                   face_count=output.get("face_count"), request=asset["payload"], images=asset["hashes"],
                   texture_sets=maps, files={p.name: digest(p) for p in stage.iterdir()
                                            if p.is_file() and p.suffix not in {".meta", ".mat"}},
                   editable_files=[p.name for p in stage.glob("*.mat")])
    write_json(stage / "meshy-receipt.json", receipt)
    target = cfg["output_dir"] / asset["name"]
    cfg["output_dir"].mkdir(parents=True, exist_ok=True)
    if target.exists():
        raise PipelineError(f"Output already exists: {target}. Preserve/rename it before restoring downloads.")
    # Stage beside output on the same volume, publish only after every file is ready.
    stage.rename(target)


def process(asset, cfg, state, client, stop):
    name = asset["name"]
    entry = state.entry(name)
    try:
        if stop.is_set():
            return
        if not entry.get("task_id"):
            # Reserve + persist BEFORE POST. Any interruption from here is ambiguous.
            state.update(name, status="submitting", fingerprint=asset["fingerprint"], credits=asset["credits"])
            uris = []
            for p, expected in zip(asset["images"], asset["hashes"]):
                raw = p.read_bytes()
                if hashlib.sha256(raw).hexdigest() != expected["sha256"]:
                    raise PipelineError("Reference changed since approval; submission stopped.")
                uris.append(f"data:{EXTENSIONS[p.suffix.lower()]};base64," + base64.b64encode(raw).decode())
            payload = dict(asset["payload"])
            payload["image_urls" if len(uris) > 1 else "image_url"] = uris if len(uris) > 1 else uris[0]
            try:
                task, retry_after = client.request("POST", asset["endpoint"], payload)
            except Rejected:
                state.update(name, status="rejected")
                raise
            task_id = task["id"]
            state.update(name, task_id=task_id, status=task["status"], next_poll=time.time() + retry_after)
            print(f"{name}: submitted {task_id}", flush=True)
        else:
            task_id = entry["task_id"]
        deadline = time.monotonic() + cfg["task_timeout_minutes"] * 60
        while not stop.is_set():
            remaining = state.entry(name).get("next_poll", 0) - time.time()
            if stop.wait(max(0, remaining)):
                return
            task, retry_after = client.request("GET", "tasks/" + quote(task_id, safe=""))
            status = task["status"]
            state.update(name, status=status, progress=task.get("progress", 0),
                         consumed_credits=task.get("consumed_credits"),
                         next_poll=time.time() + max(cfg["poll_seconds"], retry_after))
            print(f"{name}: {status} {task.get('progress', 0)}% [{task_id}]", flush=True)
            if status == "SUCCEEDED":
                stage_parent = next((p.parent for p in cfg["output_dir"].parents if p.name.casefold() == "assets"),
                                    cfg["output_dir"].parent)
                stage = stage_parent / ".meshy-staging" / name
                # Own scratch directory only. Reuse downloads by refetching current signed URLs.
                if stage.exists():
                    if stage.is_symlink():
                        raise PipelineError("Staging directory cannot be a symlink")
                    for p in stage.iterdir():
                        if p.is_file():
                            p.unlink()
                publish(asset, task, cfg, stage)
                state.update(name, status="complete")
                return
            if status in TERMINAL:
                raise PipelineError(f"Task ended {status}; inspect task {task_id} in Meshy. No paid retry.")
            if status not in {"PENDING", "IN_PROGRESS"}:
                raise PipelineError(f"Unexpected task status {status}")
            if time.monotonic() >= deadline:
                raise PipelineError("Polling timed out; task remains saved. Run resume later.")
    except Exception as error:
        # Do not save raw exception strings: urllib errors may contain signed URLs.
        print(f"{name}: {error if isinstance(error, PipelineError) else type(error).__name__}; task state retained.", flush=True)
        return False
    return True


def plan(assets, cfg, state):
    new, resume, blocked = [], [], []
    for asset in assets:
        name = asset["name"]
        entry = state.entry(name)
        target = cfg["output_dir"] / name
        if entry and entry.get("fingerprint") != asset["fingerprint"]:
            raise PipelineError(f"{name}: input/settings changed for a tracked asset; use a new name.")
        if completed(target, asset["fingerprint"]):
            status = "SKIP complete"
        elif target.exists():
            raise PipelineError(f"{name}: output exists but is incomplete/modified. Preserve or rename it first.")
        elif entry.get("status") in TERMINAL | {"rejected", "submitting"} and not entry.get("task_id"):
            status = "BLOCKED: reconcile submission using attach"
            blocked.append(asset)
        elif entry.get("status") in TERMINAL:
            status = "BLOCKED: failed/canceled task (no automatic paid retry)"
            blocked.append(asset)
        elif entry.get("task_id"):
            status = f"RESUME {entry['task_id']} (0 new credits)"
            resume.append(asset)
        else:
            status = f"NEW ~{asset['credits']} credits"
            new.append(asset)
        print(f"{name}: {status} | {len(asset['images'])} image(s), {asset['payload']['target_polycount']} target faces")
    cost = sum(a["credits"] for a in new)
    print(f"\nNew requests: {len(new)} | estimated new cost: {cost} credits")
    print(f"Batch reserved so far: {state.committed()} | maximum: {cfg['max_credits']} credits")
    print(f"Pricing snapshot: {cfg['pricing_checked']}; estimate only, verify Meshy pricing before approving.")
    return new, resume, blocked, cost


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", nargs="?", default="plan", choices=["plan", "run", "resume", "attach"])
    parser.add_argument("--config", type=Path, default=Path(__file__).with_name("config.json"))
    parser.add_argument("--asset", help="Asset name for attach")
    parser.add_argument("--task-id", help="Existing Meshy v2 task ID for attach; never creates a task")
    selection = parser.add_mutually_exclusive_group()
    selection.add_argument("--only", nargs="+", help="Process only these exact asset names (overrides config selection)")
    selection.add_argument("--all", dest="all_assets", action="store_true", help="Ignore config selection; budget and approval still apply")
    args = parser.parse_args(argv)
    cfg = load_config(args.config.resolve())
    names = (None if args.command == "attach" or args.all_assets else
             args.only if args.only is not None else cfg.get("selected_assets"))
    assets = select_assets(scan(cfg), names)
    with batch_lock(cfg["state_file"]):
        state = State(cfg["state_file"])
        new, pending, blocked, cost = plan(assets, cfg, state)
        if args.command == "plan":
            return 0
        if args.command == "run" and state.committed() + cost > cfg["max_credits"]:
            raise PipelineError("Batch credit budget exceeded. Reduce inputs or explicitly increase max_credits in config.")
        if args.command == "run" and blocked:
            raise PipelineError("Resolve blocked entries first, or use resume for existing known tasks only.")
        selected = pending + (new if args.command == "run" else [])
        if args.command != "attach" and not selected:
            print("Nothing to do." if not new else "Resume never creates tasks. Use run to approve new assets.")
            return 0
        key = os.environ.get("MESHY_API_KEY", "").strip()
        if not key:
            raise PipelineError("Set MESHY_API_KEY in your environment; never put it in config.json.")
        client = Client(key, cfg["requests_per_second"])
        if args.command == "attach":
            match = next((a for a in assets if a["name"] == args.asset), None)
            if not match or not args.task_id or not re.fullmatch(r"[A-Za-z0-9-]+", args.task_id):
                raise PipelineError("attach requires --asset NAME and --task-id ID")
            if state.entry(args.asset).get("task_id"):
                raise PipelineError("Asset already has a task ID; use resume.")
            task, delay = client.request("GET", "tasks/" + quote(args.task_id, safe=""))
            if task.get("type") != match["endpoint"]:
                raise PipelineError("Task type does not match this asset")
            state.update(args.asset, task_id=task["id"], fingerprint=match["fingerprint"],
                         credits=match["credits"], status=task["status"], next_poll=time.time() + delay)
            print("Attached existing task. Run resume to download. You are responsible for matching the correct asset.")
            return 0
        if args.command == "run" and new:
            approval = f"GENERATE {cost} CREDITS"
            print(f"\nThis uploads the listed reference images to Meshy and spends credits. Type: {approval}")
            try:
                answer = input("> ")
            except EOFError:
                answer = ""
            if answer != approval:
                print("Not approved. No generation requests submitted.")
                return 0
        # Recheck inputs after approval and before starting any worker.
        if [(a["name"], a["fingerprint"]) for a in select_assets(scan(cfg), names)] != [(a["name"], a["fingerprint"]) for a in assets]:
            raise PipelineError("Inputs changed after planning; run the plan again.")
        stop = threading.Event()
        pool = ThreadPoolExecutor(max_workers=cfg["concurrency"])
        futures = [pool.submit(process, a, cfg, state, client, stop) for a in selected]
        try:
            results = [f.result() for f in futures]
            return 1 if blocked or any(result is False for result in results) else 0
        except KeyboardInterrupt:
            stop.set()
            for f in futures:
                f.cancel()
            print("\nStopping; known tasks can resume. Uncertain submissions must be reconciled with attach.")
            return 130
        finally:
            pool.shutdown(wait=True, cancel_futures=True)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (PipelineError, ValueError, KeyError, OSError) as error:
        print(f"Error: {error}", file=sys.stderr)
        sys.exit(1)
