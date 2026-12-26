"""Write asset-scoped URP materials/remaps, without installing Unity editor scripts."""
import json
from pathlib import Path
import re
import struct
import uuid

from PIL import Image


def material_names(path):
    """Read material names from ASCII or 32/64-bit binary FBX; skip geometry arrays."""
    data = path.read_bytes()
    if not data.startswith(b"Kaydara FBX Binary  \x00\x1a\x00"):
        return list(dict.fromkeys(re.findall(r'Material:\s*\d+,\s*"Material::([^"\r\n]+)"', data.decode("utf-8"))))
    version = struct.unpack_from("<I", data, 23)[0]
    wide = version >= 7500
    header, size = ("<QQQB", 25) if wide else ("<IIIB", 13)
    names = []

    def walk(pos, limit, parent=""):
        while pos + size <= limit:
            end, count, prop_len, name_len = struct.unpack_from(header, data, pos)
            if end == 0:
                return
            if end > len(data) or end <= pos or count > 10000000:
                raise ValueError("Malformed FBX node")
            node = data[pos + size:pos + size + name_len].decode("utf-8")
            props_start = pos + size + name_len
            child = props_start + prop_len
            if parent == "Objects" and node == "Material":
                cursor, props = props_start, []
                for _ in range(count):
                    kind = chr(data[cursor])
                    cursor += 1
                    if kind in "SR":
                        length = struct.unpack_from("<I", data, cursor)[0]
                        cursor += 4
                        props.append(data[cursor:cursor + length])
                        cursor += length
                    elif kind in "YCBIFDL":
                        cursor += {"Y": 2, "C": 1, "B": 1, "I": 4, "F": 4, "D": 8, "L": 8}[kind]
                        props.append(None)
                    else:
                        raise ValueError("Unsupported FBX material property")
                if len(props) > 1 and isinstance(props[1], bytes):
                    name = props[1].split(b"\x00", 1)[0].decode("utf-8").removeprefix("Material::")
                    names.append(name)
            if child < end:
                walk(child, end, node)
            pos = end

    walk(27, len(data))
    return list(dict.fromkeys(names))


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "lostshard:meshy:" + name).hex


def save(path, content):
    path.write_text(content, encoding="utf-8")


def texture_meta(path, identity, normal=False, linear=False):
    value = guid(identity)
    save(Path(str(path) + ".meta"), f"""fileFormatVersion: 2
guid: {value}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 1
    sRGBTexture: {0 if linear or normal else 1}
  textureType: {1 if normal else 0}
  maxTextureSize: 8192
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 8192
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    overridden: 0
""")
    return value


def prepare(folder, asset_name, texture_sets, shader_guid, assignments):
    names = material_names(folder / (asset_name + ".fbx"))
    if not names:
        raise ValueError("FBX has no named materials; cannot create automatic Unity material remaps")
    if len(texture_sets) > 1 and set(assignments) != set(names):
        raise ValueError("Multiple texture sets require material_texture_sets mapping every FBX material name to its set index: " + repr(names))
    for name in names:
        index = assignments.get(name, 0)
        if type(index) is not int or not 0 <= index < len(texture_sets):
            raise ValueError(f"Invalid texture set index for {name}")
    textures = []
    for index, maps in enumerate(texture_sets):
        mapped = {}
        for kind, filename in maps.items():
            mapped[kind] = texture_meta(folder / filename, f"{asset_name}/{filename}",
                                        normal=kind == "normal", linear=kind not in {"base_color", "emission"})
        if "roughness" in maps:
            # URP metallic workflow: R = metallic, A = smoothness (1 - roughness).
            with Image.open(folder / maps["roughness"]) as image:
                rough = image.convert("L")
            if "metallic" in maps:
                with Image.open(folder / maps["metallic"]) as image:
                    metallic = image.convert("L").resize(rough.size)
            else:
                metallic = Image.new("L", rough.size, 0)
            zero = Image.new("L", rough.size, 0)
            packed = Image.merge("RGBA", (metallic, zero, zero, rough.point(lambda x: 255 - x)))
            filename = f"texture_{index}_unity_metallic_smoothness.png"
            packed.save(folder / filename)
            mapped["packed"] = texture_meta(folder / filename, f"{asset_name}/{filename}", linear=True)
        textures.append(mapped)
    remaps = []
    for i, name in enumerate(names):
        maps = textures[assignments.get(name, 0)]
        filename = f"material_{i}.mat"
        mat_guid = guid(f"{asset_name}/{filename}")
        keywords = [keyword for key, keyword in (("normal", "_NORMALMAP"), ("packed", "_METALLICSPECGLOSSMAP"),
                                                  ("emission", "_EMISSION")) if key in maps]
        tex = ""
        for slot, key in (("_BaseMap", "base_color"), ("_MainTex", "base_color"),
                          ("_BumpMap", "normal"), ("_MetallicGlossMap", "packed"), ("_EmissionMap", "emission")):
            ref = f"{{fileID: 2800000, guid: {maps[key]}, type: 3}}" if key in maps else "{fileID: 0}"
            tex += f"    - {slot}:\n        m_Texture: {ref}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n"
        save(folder / filename, f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_Name: {json.dumps(Path(filename).stem)}
  m_Shader: {{fileID: 4800000, guid: {shader_guid}, type: 3}}
  m_ValidKeywords: {json.dumps(keywords)}
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_CustomRenderQueue: -1
  stringTagMap:
    RenderType: Opaque
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
{tex}    m_Ints: []
    m_Floats:
    - _Surface: 0
    - _Cull: 2
    - _ZWrite: 1
    - _SrcBlend: 1
    - _DstBlend: 0
    - _Metallic: {1 if 'packed' in maps else 0}
    - _Smoothness: {1 if 'packed' in maps else 0.15}
    - _BumpScale: 1
    - _WorkflowMode: 1
    m_Colors:
    - _BaseColor: {{r: 1, g: 1, b: 1, a: 1}}
    - _Color: {{r: 1, g: 1, b: 1, a: 1}}
    - _EmissionColor: {{r: 1, g: 1, b: 1, a: 1}}
""")
        save(folder / (filename + ".meta"), f"fileFormatVersion: 2\nguid: {mat_guid}\nNativeFormatImporter:\n  mainObjectFileID: 2100000\n")
        remaps.append(f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {json.dumps(name)}
    second: {{fileID: 2100000, guid: {mat_guid}, type: 2}}
""")
    save(folder / (asset_name + ".fbx.meta"), f"""fileFormatVersion: 2
guid: {guid(asset_name + '/model.fbx')}
ModelImporter:
  serializedVersion: 22200
  externalObjects:
{''.join(remaps)}  materials:
    materialImportMode: 2
    materialLocation: 1
  meshes:
    globalScale: 1
    useFileScale: 1
    addColliders: 0
  animationType: 0
""")
