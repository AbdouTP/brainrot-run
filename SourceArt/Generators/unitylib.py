"""Helpers to generate Unity text assets (.meta, YAML) with deterministic GUIDs.

All GUIDs are derived from the asset path relative to the project root, so every
generator script can reference any asset without a shared registry.
"""
import hashlib
import os

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def rel(path):
    path = os.path.abspath(path)
    if path.startswith(PROJECT + "/"):
        return path[len(PROJECT) + 1:]
    return path


def guid(path):
    """Deterministic 32-hex GUID for a project path (abs or 'Assets/...')."""
    p = rel(path) if os.path.isabs(path) else path
    p = p.replace("\\", "/")
    return hashlib.md5(("brainrot-run:" + p).encode()).hexdigest()


def ref(path, file_id, kind=3):
    return "{fileID: %d, guid: %s, type: %d}" % (file_id, guid(path), kind)


# Standard fileIDs for main objects
FID_TEXTURE = 2800000
FID_SPRITE = 21300000
FID_AUDIO = 8300000
FID_MATERIAL = 2100000
FID_SCRIPTABLE = 11400000
FID_SCRIPT = 11500000
FID_SHADER = 4800000
FID_FONT = 12800000

_TAIL = """  userData:
  assetBundleName:
  assetBundleVariant:
"""


def _write(path, text):
    with open(path, "w", newline="\n") as f:
        f.write(text)


def meta_folder(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
{_TAIL}""")


def meta_default(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
DefaultImporter:
  externalObjects: {{}}
{_TAIL}""")


def meta_text(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
TextScriptImporter:
  externalObjects: {{}}
{_TAIL}""")


def meta_script(path, execution_order=0):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
MonoImporter:
  externalObjects: {{}}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: {execution_order}
  icon: {{instanceID: 0}}
{_TAIL}""")


def meta_asmdef(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
AssemblyDefinitionImporter:
  externalObjects: {{}}
{_TAIL}""")


def meta_shader(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
ShaderImporter:
  externalObjects: {{}}
  defaultTextures: []
  nonModifiableTextures: []
{_TAIL}""")


def meta_native(path, main_id):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: {main_id}
{_TAIL}""")


def meta_prefab(path):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
PrefabImporter:
  externalObjects: {{}}
{_TAIL}""")


def meta_font(path, family):
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 16
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames:
  - {family}
  fallbackFontReferences: []
  customCharacters:
  fontRenderingMode: 0
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
{_TAIL}""")


def meta_audio(path, streaming=False, vorbis=True, quality=0.7):
    load_type = 2 if streaming else 0
    comp = 1 if vorbis else 0
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {load_type}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: {comp}
    quality: {quality}
    conversionMode: 0
    preloadAudioData: {0 if streaming else 1}
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: {1 if streaming else 0}
  ambisonic: 0
  3D: 0
{_TAIL}""")


def meta_texture(path, sprite=False, border=(0, 0, 0, 0), repeat=False, mipmaps=None,
                 max_size=2048, filter_mode=1, readable=False, ppu=100, srgb=True, compression=1):
    """sprite: textureType 8 (Sprite single). border = (left, bottom, right, top)."""
    if mipmaps is None:
        mipmaps = not sprite
    ttype = 8 if sprite else 0
    wrap = 0 if repeat else 1
    l, b, r, t = border
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: {1 if mipmaps else 0}
    sRGBTexture: {1 if srgb else 0}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: {1 if readable else 0}
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {max_size}
  textureSettings:
    serializedVersion: 2
    filterMode: {filter_mode}
    aniso: {2 if repeat else 1}
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: {0 if sprite else 1}
  lightmap: 0
  compressionQuality: 50
  spriteMode: {1 if sprite else 0}
  spriteExtrude: 1
  spriteMeshType: {0 if sprite else 1}
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: {1 if sprite else 0}
  spriteTessellationDetail: -1
  textureType: {ttype}
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {max_size}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: Android
    maxTextureSize: {min(max_size, 1024) if not sprite else max_size}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {guid(path)[:16]}0800000000000000
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
{_TAIL}""")


def meta_model(path, animated=False, material_remaps=None):
    """FBX ModelImporter meta. animated -> Generic rig + animations imported."""
    remaps = ""
    if material_remaps:
        lines = []
        for name, mat_path in material_remaps.items():
            lines.append(f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {name}
    second: {ref(mat_path, FID_MATERIAL, 2)}""")
        remaps = "\n" + "\n".join(lines)
        ext = "  externalObjects:" + remaps
    else:
        ext = "  externalObjects: {}"
    mat_mode = 1 if material_remaps else 0
    _write(path + ".meta", f"""fileFormatVersion: 2
guid: {guid(path)}
ModelImporter:
  serializedVersion: 22200
  internalIDToNameTable: []
{ext}
  materials:
    materialImportMode: {mat_mode}
    materialName: 0
    materialSearch: 1
    materialLocation: 1
  animations:
    legacyGenerateAnimations: 4
    bakeSimulation: 0
    resampleCurves: 1
    optimizeGameObjects: 0
    removeConstantScaleCurves: 0
    motionNodeName:
    animationImportErrors:
    animationImportWarnings:
    animationRetargetingWarnings:
    animationDoRetargetingWarnings: 0
    importAnimatedCustomProperties: 0
    importConstraints: 0
    animationCompression: 1
    animationRotationError: 0.5
    animationPositionError: 0.5
    animationScaleError: 0.5
    animationWrapMode: 0
    extraExposedTransformPaths: []
    extraUserProperties: []
    clipAnimations: []
    isReadable: 0
  meshes:
    lODScreenPercentages: []
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useSRGBMaterialColor: 1
    sortHierarchyByName: 1
    importPhysicalCameras: 0
    importVisibility: 0
    importBlendShapes: 0
    importCameras: 0
    importLights: 0
    nodeNameCollisionStrategy: 1
    fileIdsGeneration: 2
    swapUVChannels: 0
    generateSecondaryUV: 0
    useFileUnits: 1
    keepQuads: 0
    weldVertices: 1
    bakeAxisConversion: 0
    preserveHierarchy: 0
    skinWeightsMode: 0
    maxBonesPerVertex: 4
    minBoneWeight: 0.001
    optimizeBones: 1
    meshOptimizationFlags: -1
    indexFormat: 0
    secondaryUVAngleDistortion: 8
    secondaryUVAreaDistortion: 15.000001
    secondaryUVHardAngle: 88
    secondaryUVMarginMethod: 1
    secondaryUVMinLightmapResolution: 40
    secondaryUVMinObjectScale: 1
    secondaryUVPackMargin: 4
    useFileScale: 1
    strictVertexDataChecks: 0
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
    normalCalculationMode: 4
    legacyComputeAllNormalsFromSmoothingGroupsWhenMeshHasBlendShape: 0
    blendShapeNormalImportMode: 1
    normalSmoothingSource: 0
  referencedClips: []
  importAnimation: {1 if animated else 0}
  lastHumanDescriptionAvatarSource: {{instanceID: 0}}
  autoGenerateAvatarMappingIfUnspecified: 1
  animationType: {2 if animated else 0}
  humanoidOversampling: 1
  avatarSetup: {1 if animated else 0}
  addHumanoidExtraRootOnlyWhenUsingAvatar: 1
  importBlendShapeDeformPercent: 1
  remapMaterialsIfMaterialImportModeIsNone: 0
  additionalBone: 0
{_TAIL}""")


def yaml_header():
    return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"


def color(c):
    r, g, b = c[:3]
    a = c[3] if len(c) > 3 else 1.0
    return "{r: %.4f, g: %.4f, b: %.4f, a: %.4f}" % (r, g, b, a)


def hex2rgb(h, a=1.0):
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0, a)
