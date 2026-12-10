"""Generates every Unity text asset of BRAINROT RUN: materials, ScriptableObjects,
prefabs, scenes, project files and all .meta files (deterministic GUIDs).

Run after the art/audio/UI generators:  python3 gen/unity_assets.py
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
from unitylib import (PROJECT, guid, ref, meta_folder, meta_default, meta_text, meta_script,
                      meta_asmdef, meta_shader, meta_native, meta_prefab, meta_font, meta_audio,
                      meta_texture, meta_model, yaml_header, color, hex2rgb,
                      FID_TEXTURE, FID_SPRITE, FID_AUDIO, FID_MATERIAL, FID_SCRIPTABLE, FID_SCRIPT,
                      FID_SHADER)
from game_data import CHARACTERS, BIOMES, POWERUPS

A = "Assets"
P = lambda *parts: os.path.join(PROJECT, *parts)
DIMS = json.load(open(os.path.join(os.path.dirname(__file__), "model_dims.json")))

SH_TOON = "Assets/Shaders/BR_Toon.shader"
SH_UNLIT = "Assets/Shaders/BR_UnlitTransparent.shader"
SH_SKY = "Assets/Shaders/BR_Sky.shader"

written = []


def write(rel_path, text):
    full = P(rel_path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    with open(full, "w", newline="\n", encoding="utf-8") as f:
        f.write(text)
    written.append(rel_path)


def s(v):
    """YAML scalar for a string (always double-quoted, ASCII escaped)."""
    if v is None or v == "":
        return ""
    return json.dumps(v, ensure_ascii=True)


def mref(path):
    return ref(path, FID_MATERIAL, 2)


def soref(path):
    return ref(path, FID_SCRIPTABLE, 2)


def spref(path):
    return ref(path, FID_SPRITE, 3)


def auref(path):
    return ref(path, FID_AUDIO, 3)


def script_ref(cs_path):
    return ref(cs_path, FID_SCRIPT, 3)


def vec3(v):
    return "{x: %g, y: %g, z: %g}" % tuple(v)


def vec2(v):
    return "{x: %g, y: %g}" % tuple(v)


def lin(c, k):
    return (c[0] * k, c[1] * k, c[2] * k, 1.0)


# --------------------------------------------------------------------------- materials
def material(path, name, shader, textures=None, floats=None, colors=None, instancing=False, queue=-1):
    textures = textures or {}
    floats = floats or {}
    colors = colors or {}
    tex_lines = []
    for prop, tex in textures.items():
        tref = ref(tex, FID_TEXTURE, 3) if tex else "{fileID: 0}"
        tex_lines.append(f"""    - {prop}:
        m_Texture: {tref}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}""")
    fl = "\n".join(f"    - {k}: {v:g}" for k, v in floats.items())
    co = "\n".join(f"    - {k}: {color(v)}" for k, v in colors.items())
    text = yaml_header() + f"""--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {ref(shader, FID_SHADER, 3)}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: {1 if instancing else 0}
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: {queue}
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:{chr(10) + chr(10).join(tex_lines) if tex_lines else " []"}
    m_Ints: []
    m_Floats:{chr(10) + fl if fl else " []"}
    m_Colors:{chr(10) + co if co else " []"}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
"""
    write(path, text)
    meta_native(P(path), FID_MATERIAL)
    return path


MAT_CHAR = "Assets/Materials/Characters/M_Char_{}_{}.mat"
MAT_PROPS = "Assets/Materials/Props/M_Props.mat"
MAT_PICKUPS = "Assets/Materials/Props/M_Pickups.mat"
MAT_ROAD = "Assets/Materials/Environment/M_Road_{}.mat"
MAT_GROUND = "Assets/Materials/Environment/M_Ground_{}.mat"
FXDIR = "Assets/Resources/Materials/FX/"
TEX_FX = "Assets/Art/Textures/FX/{}.png"


def toon(path, name, tex, **kw):
    floats = {"_ShadeSoftness": kw.get("soft", 0.06), "_RimStrength": kw.get("rim", 0.25),
              "_RimPower": kw.get("rim_power", 3.0), "_Emission": kw.get("emission", 0.0),
              "_CurveFactor": kw.get("curve", 1.0)}
    colors = {"_Color": kw.get("color", (1, 1, 1, 1)), "_Tint": (1, 1, 1, 1),
              "_ShadeColor": kw.get("shade", (0.62, 0.58, 0.78, 1)), "_RimColor": kw.get("rim_color", (1, 1, 1, 1))}
    return material(path, name, SH_TOON, {"_MainTex": tex}, floats, colors, instancing=True)


def unlit(path, name, tex, src=5, dst=10, zwrite=0, cull=0, col=(1, 1, 1, 1), fresnel=0.0, fpow=2.0, fog=1.0, curve=1.0):
    floats = {"_SrcBlend": src, "_DstBlend": dst, "_ZWrite": zwrite, "_Cull": cull, "_Fresnel": fresnel,
              "_FresnelPower": fpow, "_FogAmount": fog, "_CurveFactor": curve}
    return material(path, name, SH_UNLIT, {"_MainTex": tex}, floats, {"_Color": col}, instancing=True)


def make_materials():
    for c in CHARACTERS:
        for sk in c["skins"]:
            toon(MAT_CHAR.format(c["id"], sk["id"]), f"M_Char_{c['id']}_{sk['id']}",
                 f"Assets/Art/Textures/Characters/T_Char_{c['id']}_{sk['id']}.png",
                 rim=0.32, rim_power=2.6, shade=(0.66, 0.6, 0.8, 1))
    toon(MAT_PROPS, "M_Props", "Assets/Art/Textures/Props/T_Props_Palette.png", rim=0.18)
    toon(MAT_PICKUPS, "M_Pickups", "Assets/Art/Textures/Props/T_Props_Palette.png",
         rim=0.55, rim_power=2.0, emission=0.28, rim_color=(1, 0.97, 0.8, 1))
    for b in BIOMES:
        toon(MAT_ROAD.format(b["id"]), f"M_Road_{b['id']}", f"Assets/Art/Textures/Environment/T_road_{b['id']}.png",
             rim=0.0, shade=(0.8, 0.78, 0.86, 1))
        toon(MAT_GROUND.format(b["id"]), f"M_Ground_{b['id']}", f"Assets/Art/Textures/Environment/T_ground_{b['id']}.png",
             rim=0.0, shade=(0.8, 0.78, 0.86, 1))
    material("Assets/Resources/Materials/Environment/M_Sky.mat", "M_Sky", SH_SKY, {},
             {"_HorizonSharpness": 1.6, "_SunStrength": 0.35})
    unlit(FXDIR + "M_FX_Sparkle.mat", "M_FX_Sparkle", TEX_FX.format("fx_sparkle"), 5, 1, fog=0.3)
    unlit(FXDIR + "M_FX_Star.mat", "M_FX_Star", TEX_FX.format("fx_star"), 5, 10, fog=0.3)
    unlit(FXDIR + "M_FX_Cloud.mat", "M_FX_Cloud", TEX_FX.format("fx_cloud"), 5, 10, fog=0.8)
    unlit(FXDIR + "M_FX_Ring.mat", "M_FX_Ring", TEX_FX.format("fx_ring"), 5, 1, fog=0.3)
    unlit(FXDIR + "M_FX_Soft.mat", "M_FX_Soft", TEX_FX.format("fx_soft_circle"), 5, 1, fog=0.3)
    unlit(FXDIR + "M_FX_Speedline.mat", "M_FX_Speedline", TEX_FX.format("fx_speedline"), 5, 1, fog=0.0, curve=0.0)
    unlit(FXDIR + "M_BlobShadow.mat", "M_BlobShadow", TEX_FX.format("fx_blob_shadow"), 5, 10, col=(1, 1, 1, 0.85), fog=0.0)
    unlit(FXDIR + "M_Shield.mat", "M_Shield", None, 5, 10, cull=2, col=(0.35, 0.8, 1.0, 0.18), fresnel=0.9, fpow=2.2, fog=0.0)


# --------------------------------------------------------------------------- ScriptableObjects
SCRIPTS = "Assets/Scripts/"


def so_asset(path, cs_rel, name, body):
    text = yaml_header() + f"""--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {script_ref(SCRIPTS + cs_rel)}
  m_Name: {name}
  m_EditorClassIdentifier:
{body}"""
    write(path, text)
    meta_native(P(path), FID_SCRIPTABLE)
    return path


def yaml_list(items, indent="  "):
    if not items:
        return " []"
    return "\n" + "\n".join(f"{indent}- {x}" for x in items)


def parse_defaults(cs_path):
    """Reads `public <type> <name> = <value>;` fields (float/int/bool) from a C# file."""
    out = []
    for line in open(P(cs_path), encoding="utf-8"):
        m = re.match(r"\s*public (float|int|bool) (\w+) = ([^;]+);", line)
        if not m:
            continue
        t, n, v = m.groups()
        v = v.strip()
        if t == "float":
            v = v.rstrip("f")
        elif t == "bool":
            v = "1" if v == "true" else "0"
        out.append((n, v))
    return out


D = "Assets/Data/"
DB = "Assets/Resources/Data/GameDatabase.asset"
CFG = D + "Config/GameConfig.asset"
ADS = D + "Config/AdConfig.asset"
SHOP = D + "Config/ShopConfig.asset"
MISS = D + "Config/MissionConfig.asset"
DAILY = D + "Config/DailyRewardConfig.asset"
AUDIO = D + "Config/AudioLibrary.asset"
OBSDB = D + "Obstacles/ObstacleDatabase.asset"
CHAR_SO = D + "Characters/CH_{}.asset"
PU_SO = D + "PowerUps/PU_{}.asset"
BIOME_SO = D + "Biomes/BIOME_{}.asset"

RARITY = {"Common": 0, "Rare": 1, "Epic": 2, "Legendary": 3}
PU_TYPE = {"magnet": 0, "shield": 1, "turbo": 2, "multiplier": 3}
PU_COLOR = {"magnet": "#FF4A5A", "shield": "#2FA8FF", "turbo": "#FF9A1F", "multiplier": "#FFC531"}


def make_game_config():
    body = "\n".join(f"  {n}: {v}" for n, v in parse_defaults(SCRIPTS + "Core/GameConfig.cs")) + "\n"
    so_asset(CFG, "Core/GameConfig.cs", "GameConfig", body)


def make_characters():
    paths = []
    for c in CHARACTERS:
        height = round(DIMS[f"Characters/CH_{c['id']}"]["uy"][1], 2)
        skins = []
        for sk in c["skins"]:
            skins.append(f"""  - id: {s(sk['id'])}
    displayName: {s(sk['name'])}
    price: {sk['price']}
    material: {mref(MAT_CHAR.format(c['id'], sk['id']))}
    icon: {spref(f"Assets/UI/Resources/UI/Characters/char_{c['id']}_{sk['id']}.png")}""")
        body = f"""  id: {s(c['id'])}
  displayName: {s(c['name'])}
  description: {s(c['desc'])}
  rarity: {RARITY[c['rarity']]}
  price: {c['price']}
  modelPath: {s('Models/Characters/CH_' + c['id'])}
  height: {height}
  voice: {auref(f"Assets/Resources/Audio/Voices/voice_{c['voice']}.wav")}
  skins:
{chr(10).join(skins)}
"""
        paths.append(so_asset(CHAR_SO.format(c["id"]), "Economy/CharacterData.cs", "CH_" + c["id"], body))
    return paths


def make_powerups():
    paths = []
    for p in POWERUPS:
        body = f"""  type: {PU_TYPE[p['id']]}
  displayName: {s(p['name'])}
  description: {s(p['desc'])}
  icon: {spref(f"Assets/UI/Resources/UI/PowerUps/pu_{p['id']}.png")}
  color: {color(hex2rgb(PU_COLOR[p['id']]))}
  modelPath: {s('Models/Pickups/pu_' + p['id'])}
  baseDuration: {p['base']}
  durationPerLevel: {p['per_level']}
  upgradeCosts:
  - 500
  - 1200
  - 2500
  - 5000
  - 9000
  pickupSound: {auref("Assets/Resources/Audio/SFX/sfx_powerup.wav")}
"""
        paths.append(so_asset(PU_SO.format(p["id"]), "Economy/PowerUpData.cs", "PU_" + p["id"], body))
    return paths


def decor(model, weight=1.0, minX=None, maxX=None, footprint=None, scale=(0.95, 1.1), face=True, rand=False, gap=0.0):
    d = DIMS["Environment/" + model]
    width = d["ux"][1] - d["ux"][0]
    depth = d["uz"][1] - d["uz"][0]
    along = depth if (rand or not face) else width
    across = width if (rand or not face) else depth
    if rand:
        along = across = max(width, depth)
    if footprint is None:
        footprint = round(along * scale[1] + gap, 2)
    if minX is None:
        minX = round(5.6 + across * scale[1] * 0.5, 2)
    if maxX is None:
        maxX = round(minX + 2.5, 2)
    return dict(modelPath="Models/Environment/" + model, weight=weight, minX=minX, maxX=maxX,
                footprint=footprint, minScale=scale[0], maxScale=scale[1], faceRoad=1 if face else 0,
                randomYaw=1 if rand else 0)


BIOME_DECOR = {
    "city": dict(
        far=[decor("env_building_a", 1.0, gap=0.6), decor("env_building_a2", 1.0, gap=0.6),
             decor("env_building_b", 1.0, gap=0.6), decor("env_building_b2", 1.0, gap=0.6),
             decor("env_building_c", 0.8, gap=0.8), decor("env_tree_round", 0.6, minX=8.0, maxX=9.5, rand=True)],
        near=[decor("env_lamp_post", 1.4, scale=(1, 1)), decor("env_hydrant", 0.7, scale=(1, 1)),
              decor("env_bench", 0.8, scale=(1, 1)), decor("env_tree_round", 0.7, rand=True, scale=(0.8, 0.95))],
        nearSpacing=11.0, nearX=6.0),
    "tropical": dict(
        far=[decor("env_palm_tree", 1.2, minX=8.5, maxX=12.0, rand=True), decor("env_palm_tree2", 1.2, minX=8.5, maxX=12.0, rand=True),
             decor("env_beach_hut", 0.9, gap=1.5), decor("env_rock_tropical", 0.7, minX=8.0, maxX=13.0, rand=True, scale=(1.2, 1.8)),
             decor("env_umbrella", 0.6, minX=8.0, maxX=11.0, rand=True)],
        near=[decor("env_surfboard", 1.0, scale=(1, 1.1), rand=True), decor("env_umbrella", 0.6, rand=True, scale=(0.8, 0.9)),
              decor("env_rock_tropical", 0.6, rand=True, scale=(0.6, 0.8))],
        nearSpacing=13.0, nearX=6.4),
    "desert": dict(
        far=[decor("env_mesa", 0.8, minX=17.0, maxX=24.0, rand=True, scale=(1.0, 1.4)), decor("env_adobe_house", 1.0, gap=1.2),
             decor("env_cactus_a", 1.2, minX=8.0, maxX=12.0, rand=True), decor("env_rock_desert", 0.8, minX=8.0, maxX=13.0, rand=True, scale=(1.2, 2.0))],
        near=[decor("env_cactus_b", 1.2, rand=True, scale=(0.9, 1.2)), decor("env_wooden_sign", 0.6, scale=(1, 1)),
              decor("env_rock_desert", 0.5, rand=True, scale=(0.5, 0.7))],
        nearSpacing=12.0, nearX=6.3),
    "candy": dict(
        far=[decor("env_gumdrop_house", 1.0, gap=1.2), decor("env_cupcake", 0.9, minX=8.5, maxX=12.0, rand=True, scale=(1.2, 1.6)),
             decor("env_lollipop_tree", 1.0, minX=8.0, maxX=11.0, rand=True, scale=(1.0, 1.3)),
             decor("env_lollipop_tree2", 1.0, minX=8.0, maxX=11.0, rand=True, scale=(1.0, 1.3)),
             decor("env_donut", 0.7, minX=9.0, maxX=12.0, scale=(1.3, 1.7))],
        near=[decor("env_candy_cane", 1.3, scale=(1, 1.1)), decor("env_lollipop_tree", 0.5, rand=True, scale=(0.5, 0.6))],
        nearSpacing=10.0, nearX=6.0),
}


def decor_yaml(lst):
    if not lst:
        return " []"
    out = []
    for e in lst:
        out.append(f"""  - modelPath: {s(e['modelPath'])}
    weight: {e['weight']:g}
    minX: {e['minX']:g}
    maxX: {e['maxX']:g}
    footprint: {e['footprint']:g}
    minScale: {e['minScale']:g}
    maxScale: {e['maxScale']:g}
    faceRoad: {e['faceRoad']}
    randomYaw: {e['randomYaw']}""")
    return "\n" + "\n".join(out)


def make_biomes():
    paths = []
    for i, b in enumerate(BIOMES):
        light = lin(hex2rgb(b["light"]), 0.92)
        amb_raw = hex2rgb(b["ambient"])
        k = 0.58 / max(amb_raw[:3])
        amb = lin(amb_raw, k)
        dec = BIOME_DECOR[b["id"]]
        body = f"""  id: {s(b['id'])}
  displayName: {s(b['name'])}
  maskBit: {1 << i}
  skyTop: {color(hex2rgb(b['sky_top']))}
  skyHorizon: {color(hex2rgb(b['sky_bottom']))}
  fogColor: {color(hex2rgb(b['fog']))}
  lightColor: {color(light)}
  ambientColor: {color(amb)}
  lightDirection: {vec3((-0.35, 0.85, -0.4))}
  fogStart: 70
  fogEnd: 190
  curve: {vec2(b['curve'])}
  roadMaterial: {mref(MAT_ROAD.format(b['id']))}
  groundMaterial: {mref(MAT_GROUND.format(b['id']))}
  farDecor:{decor_yaml(dec['far'])}
  nearDecor:{decor_yaml(dec['near'])}
  nearSpacing: {dec['nearSpacing']}
  nearX: {dec['nearX']}
"""
        paths.append(so_asset(BIOME_SO.format(b["id"]), "Environment/BiomeData.cs", "BIOME_" + b["id"], body))
    return paths


# Obstacles: id, model, kind, bottom, top, halfLength, halfWidth, canMove, mask, weight, minDistance
OBSTACLES = [
    ("barrier_low", "obs_barrier_low", 0, 0.0, 1.1, 0.35, 1.1, 0, 15, 1.2, 0),
    ("barrier_high", "obs_barrier_high", 1, 1.25, 1.9, 0.3, 1.15, 0, 15, 1.0, 60),
    ("crate", "obs_crate", 0, 0.0, 1.13, 0.7, 0.7, 0, 15, 1.0, 0),
    ("rock", "obs_rock", 0, 0.0, 1.16, 0.83, 1.0, 0, 6, 1.1, 0),
    ("hole", "obs_hole", 3, 0.0, 0.15, 1.5, 1.15, 0, 15, 0.7, 150),
    ("wall", "obs_wall", 2, 0.0, 3.04, 0.43, 1.23, 0, 15, 1.0, 0),
    ("tunnel", "obs_tunnel", 1, 1.1, 1.71, 1.6, 1.25, 0, 15, 0.8, 100),
    ("car_red", "obs_car_red", 2, 0.0, 2.35, 2.22, 1.1, 1, 15, 0.9, 0),
    ("car_taxi", "obs_car_taxi", 2, 0.0, 2.24, 2.22, 1.1, 1, 15, 0.8, 0),
]
PREFAB_OBS = "Assets/Prefabs/Obstacles/OBS_{}.prefab"
PREFAB_COIN = "Assets/Prefabs/Pickups/Coin.prefab"
PREFAB_PU = "Assets/Prefabs/Pickups/PU_{}.prefab"
ROOT_ID = 1000000001  # fileID of the prefab root GameObject


def prefab(path, name, components):
    """components: list of (script_rel, body) for MonoBehaviours on the root."""
    go, tr = ROOT_ID, ROOT_ID + 1
    comp_ids = [ROOT_ID + 2 + i for i in range(len(components))]
    comp_list = "\n".join(f"  - component: {{fileID: {c}}}" for c in [tr] + comp_ids)
    text = yaml_header() + f"""--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{comp_list}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tr}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
"""
    for cid, (script, body) in zip(comp_ids, components):
        text += f"""--- !u!114 &{cid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {script_ref(SCRIPTS + script)}
  m_Name:
  m_EditorClassIdentifier:
{body}"""
    write(path, text)
    meta_prefab(P(path))
    return path


def prefab_ref(path):
    return ref(path, ROOT_ID, 3)


def holder(model, mat):
    return ("Obstacles/ModelHolder.cs", f"""  modelPath: {s(model)}
  materials:
  - {mref(mat)}
  localOffset: {{x: 0, y: 0, z: 0}}
  localEuler: {{x: 0, y: 0, z: 0}}
  scale: 1
""")


def make_prefabs_and_obstacle_db():
    defs = []
    for oid, model, kind, bottom, top, hl, hw, move, mask, weight, mind in OBSTACLES:
        pth = prefab(PREFAB_OBS.format(oid), "OBS_" + oid,
                     [holder("Models/Obstacles/" + model, MAT_PROPS),
                      ("Obstacles/Obstacle.cs", f"  definitionId: {s(oid)}\n")])
        defs.append(f"""  - id: {s(oid)}
    prefab: {prefab_ref(pth)}
    kind: {kind}
    bottom: {bottom:g}
    top: {top:g}
    halfLength: {hl:g}
    halfWidth: {hw:g}
    canMove: {move}
    biomeMask: {mask}
    weight: {weight:g}
    minDistance: {mind:g}""")
    coin = prefab(PREFAB_COIN, "Coin", [holder("Models/Pickups/coin", MAT_PICKUPS),
                                         ("Obstacles/Pickup.cs", "  kind: 0\n  powerUp: 0\n  spinSpeed: 180\n")])
    pus = []
    for p in POWERUPS:
        pus.append(prefab(PREFAB_PU.format(p["id"]), "PU_" + p["id"],
                          [holder("Models/Pickups/pu_" + p["id"], MAT_PICKUPS),
                           ("Obstacles/Pickup.cs", f"  kind: 1\n  powerUp: {PU_TYPE[p['id']]}\n  spinSpeed: 120\n")]))
    body = f"""  obstacles:
{chr(10).join(defs)}
  coinPrefab: {prefab_ref(coin)}
  powerUpPrefabs:{yaml_list([prefab_ref(x) for x in pus])}
  biomeGateModel: {s('Models/Environment/env_tunnel_arch')}
  roadModel: {s('Models/Environment/env_road')}
  propsMaterial: {mref(MAT_PROPS)}
  movingCarSpeed: 9
  movingCarActivationDistance: 60
"""
    so_asset(OBSDB, "Obstacles/ObstacleDatabase.cs", "ObstacleDatabase", body)


MISSIONS = [
    (0, "Ramasse {0} pièces", (150, 300, 600), (150, 250, 400)),
    (1, "Cours {0} m en une seule partie", (500, 1000, 2000), (150, 250, 450)),
    (2, "Saute {0} fois", (25, 50, 100), (120, 200, 350)),
    (3, "Glisse {0} fois", (20, 40, 80), (120, 200, 350)),
    (4, "Ramasse {0} bonus", (3, 6, 10), (150, 250, 400)),
    (5, "Joue {0} parties", (3, 5, 8), (100, 180, 300)),
    (6, "Fais un score de {0} en une partie", (1500, 4000, 8000), (200, 300, 500)),
    (7, "Change de voie {0} fois", (60, 120, 250), (120, 200, 350)),
    (8, "Ramasse {0} pièces en une partie", (80, 160, 300), (150, 250, 400)),
]


def make_configs():
    tpl = []
    for t, desc, targets, rewards in MISSIONS:
        tpl.append(f"""  - type: {t}
    description: {s(desc)}
    targets:{yaml_list(targets, '    ')}
    rewards:{yaml_list(rewards, '    ')}""")
    so_asset(MISS, "Economy/MissionConfig.cs", "MissionConfig",
             f"  missionsPerDay: 3\n  templates:\n{chr(10).join(tpl)}\n  allCompletedBonus: 300\n")
    so_asset(DAILY, "Economy/DailyRewardConfig.cs", "DailyRewardConfig",
             "  rewards:" + yaml_list([100, 150, 200, 300, 400, 500, 1000]) + "\n  allowAdDouble: 1\n")
    products = [("coins_pack_small", "Petit sac de pièces", 0, 2500, 0),
                ("coins_pack_medium", "Coffre de pièces", 0, 7000, 0),
                ("coins_pack_large", "Montagne de pièces", 0, 16000, 0),
                ("remove_ads", "Sans publicités entre les parties", 1, 0, 1)]
    pl = []
    for pid, title, kind, coins, rm in products:
        pl.append(f"""  - productId: {s(pid)}
    title: {s(title)}
    kind: {kind}
    coins: {coins}
    removesAds: {rm}
    fallbackPrice: {s('--')}""")
    so_asset(SHOP, "Economy/ShopConfig.cs", "ShopConfig", f"""  chestPrice: 750
  chestMinCoins: 300
  chestMaxCoins: 1500
  freeCoinsAmount: 150
  freeCoinsPerDay: 3
  enableRealMoneyPurchases: 0
  products:
{chr(10).join(pl)}
""")
    so_asset(ADS, "Ads/AdConfig.cs", "AdConfig", f"""  androidAppId: {s('ca-app-pub-3940256099942544~3347511713')}
  androidRewardedId: {s('ca-app-pub-3940256099942544/5224354917')}
  androidInterstitialId: {s('ca-app-pub-3940256099942544/1033173712')}
  testMode: 1
  testDeviceIds: []
  tagForChildDirectedTreatment: 1
  tagForUnderAgeOfConsent: 1
  maxAdContentRating: 0
  nonPersonalizedAdsOnly: 1
  interstitialsEnabled: 1
  interstitialEveryNRuns: 3
  interstitialMinIntervalSeconds: 90
  interstitialFreeRunsPerSession: 2
  rewardedDoubleCoins: 1
  rewardedRevive: 1
  rewardedDailyExtra: 1
  rewardedFreeCoins: 1
  useSimulatedAdsWhenNoSdk: 1
  simulatedAdDuration: 3
  initializationTimeout: 6
""")


SOUNDS = [  # id, volume, pitchMin, pitchMax, cooldown
    ("click", 0.7, 1.0, 1.0, 0.03), ("back", 0.7, 1.0, 1.0, 0.03), ("error", 0.7, 1.0, 1.0, 0.1),
    ("reward", 0.9, 1.0, 1.0, 0.1), ("purchase", 0.9, 1.0, 1.0, 0.1), ("mission", 0.9, 1.0, 1.0, 0.2),
    ("jump", 0.65, 0.95, 1.06, 0.05), ("land", 0.5, 0.95, 1.05, 0.08), ("slide", 0.6, 0.95, 1.05, 0.08),
    ("whoosh", 0.55, 0.92, 1.08, 0.05), ("stumble", 0.8, 1.0, 1.0, 0.2), ("crash", 1.0, 1.0, 1.0, 0.2),
    ("shield_break", 0.9, 1.0, 1.0, 0.2), ("coin", 0.45, 1.0, 1.0, 0.02), ("powerup", 0.9, 1.0, 1.0, 0.1),
    ("powerup_end", 0.7, 1.0, 1.0, 0.2), ("magnet", 0.75, 1.0, 1.0, 0.2), ("turbo", 0.85, 1.0, 1.0, 0.2),
    ("countdown", 0.8, 1.0, 1.0, 0.1), ("go", 0.9, 1.0, 1.0, 0.1), ("biome", 0.8, 1.0, 1.0, 0.5),
    ("revive", 0.9, 1.0, 1.0, 0.3), ("record", 0.9, 1.0, 1.0, 0.5), ("gameover", 0.9, 1.0, 1.0, 0.5),
]


def make_audio_library():
    entries = []
    for sid, vol, p0, p1, cd in SOUNDS:
        entries.append(f"""  - id: {s(sid)}
    clips:
    - {auref(f"Assets/Resources/Audio/SFX/sfx_{sid}.wav")}
    volume: {vol:g}
    pitchMin: {p0:g}
    pitchMax: {p1:g}
    cooldown: {cd:g}""")
    so_asset(AUDIO, "Audio/AudioLibrary.cs", "AudioLibrary", f"""  menuMusic: {auref("Assets/Resources/Audio/Music/music_menu.ogg")}
  gameMusic: {auref("Assets/Resources/Audio/Music/music_game.ogg")}
  musicVolume: 0.55
  sounds:
{chr(10).join(entries)}
""")


def make_database(chars, pus, biomes):
    so_asset(DB, "Core/GameDatabase.cs", "GameDatabase", f"""  config: {soref(CFG)}
  characters:{yaml_list([soref(x) for x in chars])}
  powerUps:{yaml_list([soref(x) for x in pus])}
  biomes:{yaml_list([soref(x) for x in biomes])}
  obstacles: {soref(OBSDB)}
  missions: {soref(MISS)}
  dailyRewards: {soref(DAILY)}
  shop: {soref(SHOP)}
  ads: {soref(ADS)}
  audio: {soref(AUDIO)}
""")


# --------------------------------------------------------------------------- scenes
SCENES = [
    ("BootScene", "UI/BootController.cs", (0.36, 0.2, 0.62)),
    ("MainMenuScene", "UI/MainMenuController.cs", (0.36, 0.2, 0.62)),
    ("GameplayScene", "Gameplay/GameplayController.cs", (0.55, 0.8, 1.0)),
    ("CharacterSelectionScene", "UI/CharacterSelectionController.cs", (0.36, 0.2, 0.62)),
    ("ShopScene", "UI/ShopController.cs", (0.25, 0.14, 0.45)),
]
SCENE_PATH = "Assets/Scenes/{}.unity"


def scene(name, controller, bg):
    ctrl_cls = os.path.splitext(os.path.basename(controller))[0]
    text = yaml_header() + f"""--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {{fileID: 0}}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 10
  m_Fog: 0
  m_FogColor: {{r: 0.5, g: 0.5, b: 0.5, a: 1}}
  m_FogMode: 1
  m_FogDensity: 0.01
  m_LinearFogStart: 70
  m_LinearFogEnd: 190
  m_AmbientSkyColor: {{r: 0.42, g: 0.48, b: 0.58, a: 1}}
  m_AmbientEquatorColor: {{r: 0.114, g: 0.125, b: 0.133, a: 1}}
  m_AmbientGroundColor: {{r: 0.047, g: 0.043, b: 0.035, a: 1}}
  m_AmbientIntensity: 1
  m_AmbientMode: 3
  m_SubtractiveShadowColor: {{r: 0.42, g: 0.478, b: 0.627, a: 1}}
  m_SkyboxMaterial: {{fileID: 0}}
  m_HaloStrength: 0.5
  m_FlareStrength: 1
  m_FlareFadeSpeed: 3
  m_HaloTexture: {{fileID: 0}}
  m_SpotCookie: {{fileID: 10001, guid: 0000000000000000e000000000000000, type: 0}}
  m_DefaultReflectionMode: 0
  m_DefaultReflectionResolution: 128
  m_ReflectionBounces: 1
  m_ReflectionIntensity: 1
  m_CustomReflection: {{fileID: 0}}
  m_Sun: {{fileID: 0}}
  m_UseRadianceAmbientProbe: 0
--- !u!157 &3
LightmapSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 13
  m_BakeOnSceneLoad: 0
  m_GISettings:
    serializedVersion: 2
    m_BounceScale: 1
    m_IndirectOutputScale: 1
    m_AlbedoBoost: 1
    m_EnvironmentLightingMode: 0
    m_EnableBakedLightmaps: 0
    m_EnableRealtimeLightmaps: 0
  m_LightmapEditorSettings:
    serializedVersion: 12
    m_Resolution: 2
    m_BakeResolution: 40
    m_AtlasSize: 1024
    m_AO: 0
    m_AOMaxDistance: 1
    m_CompAOExponent: 1
    m_CompAOExponentDirect: 0
    m_ExtractAmbientOcclusion: 0
    m_Padding: 2
    m_LightmapParameters: {{fileID: 0}}
    m_LightmapsBakeMode: 1
    m_TextureCompression: 1
    m_ReflectionCompression: 2
    m_MixedBakeMode: 2
    m_BakeBackend: 1
    m_PVRSampling: 1
    m_PVRDirectSampleCount: 32
    m_PVRSampleCount: 512
    m_PVRBounces: 2
    m_PVREnvironmentSampleCount: 256
    m_PVREnvironmentReferencePointCount: 2048
    m_PVRFilteringMode: 1
    m_PVRDenoiserTypeDirect: 1
    m_PVRDenoiserTypeIndirect: 1
    m_PVRDenoiserTypeAO: 1
    m_PVRFilterTypeDirect: 0
    m_PVRFilterTypeIndirect: 0
    m_PVRFilterTypeAO: 0
    m_PVREnvironmentMIS: 1
    m_PVRCulling: 1
    m_PVRFilteringGaussRadiusDirect: 1
    m_PVRFilteringGaussRadiusIndirect: 5
    m_PVRFilteringGaussRadiusAO: 2
    m_PVRFilteringAtrousPositionSigmaDirect: 0.5
    m_PVRFilteringAtrousPositionSigmaIndirect: 2
    m_PVRFilteringAtrousPositionSigmaAO: 1
    m_ExportTrainingData: 0
    m_TrainingDataDestination: TrainingData
    m_LightProbeSampleCountMultiplier: 4
  m_LightingDataAsset: {{fileID: 0}}
  m_LightingSettings: {{fileID: 0}}
--- !u!196 &4
NavMeshSettings:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_BuildSettings:
    serializedVersion: 3
    agentTypeID: 0
    agentRadius: 0.5
    agentHeight: 2
    agentSlope: 45
    agentClimb: 0.4
    ledgeDropHeight: 0
    maxJumpAcrossDistance: 0
    minRegionArea: 2
    manualCellSize: 0
    cellSize: 0.16666667
    manualTileSize: 0
    tileSize: 256
    buildHeightMesh: 0
    maxJobWorkers: 0
    preserveTilesOutsideBounds: 0
    debug:
      m_Flags: 0
  m_NavMeshData: {{fileID: 0}}
--- !u!1 &100
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: 101}}
  - component: {{fileID: 102}}
  - component: {{fileID: 103}}
  m_Layer: 0
  m_Name: Main Camera
  m_TagString: MainCamera
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &101
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 100}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 1.6, z: -9.8}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!20 &102
Camera:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 100}}
  m_Enabled: 1
  serializedVersion: 2
  m_ClearFlags: 2
  m_BackGroundColor: {color(bg)}
  m_projectionMatrixMode: 1
  m_GateFitMode: 2
  m_FOVAxisMode: 0
  m_Iso: 200
  m_ShutterSpeed: 0.005
  m_Aperture: 16
  m_FocusDistance: 10
  m_FocalLength: 50
  m_BladeCount: 5
  m_Curvature: {{x: 2, y: 11}}
  m_BarrelClipping: 0.25
  m_Anamorphism: 0
  m_SensorSize: {{x: 36, y: 24}}
  m_LensShift: {{x: 0, y: 0}}
  m_NormalizedViewPortRect:
    serializedVersion: 2
    x: 0
    y: 0
    width: 1
    height: 1
  near clip plane: 0.3
  far clip plane: 260
  field of view: 60
  orthographic: 0
  orthographic size: 5
  m_Depth: -1
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 4294967295
  m_RenderingPath: -1
  m_TargetTexture: {{fileID: 0}}
  m_TargetDisplay: 0
  m_TargetEye: 3
  m_HDR: 0
  m_AllowMSAA: 1
  m_AllowDynamicResolution: 0
  m_ForceIntoRT: 0
  m_OcclusionCulling: 0
  m_StereoConvergence: 10
  m_StereoSeparation: 0.022
--- !u!81 &103
AudioListener:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 100}}
  m_Enabled: 1
--- !u!1 &200
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: 201}}
  - component: {{fileID: 202}}
  m_Layer: 0
  m_Name: {ctrl_cls}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &201
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 200}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!114 &202
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 200}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {script_ref(SCRIPTS + controller)}
  m_Name:
  m_EditorClassIdentifier:
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {{fileID: 101}}
  - {{fileID: 201}}
"""
    path = SCENE_PATH.format(name)
    write(path, text)
    meta_default(P(path))  # scenes use DefaultImporter
    return path


def make_scenes():
    return [scene(n, c, bg) for n, c, bg in SCENES]


def make_project_files(scene_paths):
    lines = "\n".join(f"  - enabled: 1\n    path: {p}\n    guid: {guid(p)}" for p in scene_paths)
    write("ProjectSettings/EditorBuildSettings.asset", yaml_header() + f"""--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
{lines}
  m_configObjects: {{}}
  m_UseUCBPForAssetBundles: 0
""")
    write("ProjectSettings/ProjectVersion.txt", "m_EditorVersion: 6000.3.1f1\n")
    manifest = {
        "dependencies": {
            "com.unity.inputsystem": "1.14.2",
            "com.unity.render-pipelines.universal": "17.3.0",
            "com.unity.ugui": "2.0.0",
            "com.unity.modules.animation": "1.0.0",
            "com.unity.modules.audio": "1.0.0",
            "com.unity.modules.imgui": "1.0.0",
            "com.unity.modules.jsonserialize": "1.0.0",
            "com.unity.modules.particlesystem": "1.0.0",
            "com.unity.modules.ui": "1.0.0",
            "com.unity.modules.uielements": "1.0.0",
            "com.unity.modules.unitywebrequest": "1.0.0",
            "com.unity.modules.androidjni": "1.0.0",
        }
    }
    write("Packages/manifest.json", json.dumps(manifest, indent=2) + "\n")


# --------------------------------------------------------------------------- metas for existing files
SPRITE_BORDERS = {
    "Buttons/btn_rounded.png": (54, 60, 54, 54),
    "Buttons/btn_flat.png": (54, 54, 54, 54),
    "Buttons/btn_tab.png": (40, 46, 40, 40),
    "Panels/panel.png": (62, 62, 62, 62),
    "Panels/panel_soft.png": (40, 40, 40, 40),
    "Panels/pill.png": (47, 47, 47, 47),
    "Panels/pill_fill.png": (44, 44, 44, 44),
}


def char_remaps(cid):
    return {f"M_Char_{cid}": MAT_CHAR.format(cid, "classic")}


def make_metas():
    # folders
    for root, dirs, files in os.walk(P("Assets")):
        for d in dirs:
            meta_folder(os.path.join(root, d))
    for root, dirs, files in os.walk(P("Assets")):
        for f in files:
            if f.endswith(".meta"):
                continue
            full = os.path.join(root, f)
            if os.path.exists(full + ".meta"):
                continue
            r = os.path.relpath(full, PROJECT).replace("\\", "/")
            ext = os.path.splitext(f)[1].lower()
            if ext == ".cs":
                order = {"GameServices.cs": -100}.get(f, 0)
                meta_script(full, order)
            elif ext == ".asmdef":
                meta_asmdef(full)
            elif ext == ".shader":
                meta_shader(full)
            elif ext in (".cginc", ".hlsl"):
                with open(full + ".meta", "w", newline="\n") as mf:
                    mf.write(f"fileFormatVersion: 2\nguid: {guid(full)}\nShaderIncludeImporter:\n"
                             "  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")
            elif ext in (".md", ".txt", ".json"):
                meta_text(full)
            elif ext == ".ttf":
                meta_font(full, "Lilita One" if "Lilita" in f else "Fredoka")
            elif ext in (".wav", ".ogg"):
                music = "/Music/" in r
                meta_audio(full, streaming=music, vorbis=True, quality=0.6 if music else 0.75)
            elif ext == ".fbx":
                cat = r.split("/")[-2]
                if cat == "Characters":
                    cid = f[3:-4]
                    meta_model(full, animated=True, material_remaps=char_remaps(cid))
                elif f == "env_road.fbx":
                    meta_model(full, False, {"Road": MAT_ROAD.format("city"), "Ground": MAT_GROUND.format("city")})
                elif cat == "Pickups":
                    meta_model(full, False, {"M_Props": MAT_PICKUPS})
                else:
                    meta_model(full, False, {"M_Props": MAT_PROPS})
            elif ext == ".png":
                if "/UI/Resources/UI/" in r:
                    key = r.split("/UI/Resources/UI/")[1]
                    border = SPRITE_BORDERS.get(key, (0, 0, 0, 0))
                    big = key.startswith("Backgrounds/") or key.startswith("Logo/")
                    meta_texture(full, sprite=True, border=border, max_size=2048 if big else 512,
                                 compression=1)
                elif "/AppIcon/" in r or "/Marketing/" in r:
                    meta_texture(full, sprite=False, mipmaps=False, max_size=2048, compression=0)
                elif "/Textures/Environment/" in r:
                    meta_texture(full, repeat=True, mipmaps=True, max_size=512)
                elif "/Textures/Characters/" in r:
                    meta_texture(full, mipmaps=True, max_size=256)
                elif "/Textures/Props/" in r:
                    meta_texture(full, mipmaps=False, max_size=256)
                elif "/Textures/FX/" in r:
                    meta_texture(full, mipmaps=True, max_size=256)
                else:
                    meta_texture(full)
            else:
                meta_default(full)


def main():
    make_materials()
    make_game_config()
    chars = make_characters()
    pus = make_powerups()
    biomes = make_biomes()
    make_prefabs_and_obstacle_db()
    make_configs()
    make_audio_library()
    make_database(chars, pus, biomes)
    scenes = make_scenes()
    make_project_files(scenes)
    make_metas()
    print("generated", len(written), "assets")


if __name__ == "__main__":
    main()
