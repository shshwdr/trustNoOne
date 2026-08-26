import os
import re
import html
import hashlib
import time
import unicodedata
import requests

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "discordImage")
os.makedirs(OUT, exist_ok=True)

SESSION = requests.Session()
SESSION.headers.update({
    "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36",
})

META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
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
  isReadable: 1
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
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
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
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
    physicsShape: []
    bones: []
    spriteID: {sprite}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def get(url, binary=False, timeout=30, retries=4):
    last = None
    for i in range(retries):
        try:
            r = SESSION.get(url, timeout=timeout, allow_redirects=True)
            if r.status_code in (503, 429, 500):
                last = requests.HTTPError("%s %s" % (r.status_code, url))
                time.sleep(1.1 * (i + 1))
                continue
            r.raise_for_status()
            return r.content if binary else r.text
        except Exception as e:
            last = e
            time.sleep(1.1 * (i + 1))
    raise last


def slugify(name: str) -> str:
    name = unicodedata.normalize("NFKD", name)
    name = "".join(c for c in name if c.isascii())
    name = re.sub(r'[\\/:*?"<>|]+', "", name)
    name = re.sub(r"\s+", " ", name).strip(" .-")
    return name or "cover"


def write_meta(filename: str):
    path = os.path.join(OUT, filename + ".meta")
    meta = META_TEMPLATE.format(
        guid=hashlib.md5(("discordImage/" + filename).encode("utf-8")).hexdigest(),
        sprite=hashlib.md5(("sprite/" + filename).encode("utf-8")).hexdigest()[:16] + "0800000000000000",
    )
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(meta)


def save_image(filename, data):
    path = os.path.join(OUT, filename)
    if os.path.exists(path):
        return False
    with open(path, "wb") as f:
        f.write(data)
    write_meta(filename)
    print("saved", filename.encode("ascii", "replace").decode("ascii"), len(data))
    return True


for name in os.listdir(OUT):
    os.remove(os.path.join(OUT, name))

html = get("https://web.archive.org/web/20260130164556id_/https://flavedogame.itch.io/")
open(os.path.join(os.path.dirname(__file__), "itch_profile.html"), "w", encoding="utf-8").write(html)

titles = re.findall(r'class="title game_link">([^<]+)</a>', html)
imgs = re.findall(r'data-lazy_src="(https://img\.itch\.zone/[^"]+)"', html)
hrefs = re.findall(r'href="https://flavedogame\.itch\.io/([^"]+)"[^>]*class="title game_link"', html)
print("titles", len(titles), "imgs", len(imgs), "hrefs", len(hrefs))

saved = 0
for i, img in enumerate(imgs):
    title = titles[i] if i < len(titles) else "cover %d" % (i + 1)
    title = html.unescape(title)
    slug = hrefs[i] if i < len(hrefs) else ""
    ext = ".png"
    lower = img.lower()
    if ".jpg" in lower or ".jpeg" in lower:
        ext = ".jpg"
    elif ".gif" in lower:
        ext = ".gif"
    elif ".webp" in lower:
        ext = ".webp"
    try:
        data = get(img, binary=True, retries=3)
    except Exception as e:
        print("fail img", slugify(title), e)
        continue
    if save_image(slugify(title) + ext, data):
        saved += 1
    if slug:
        save_image(slugify(slug) + ext, data)

print("done", saved)
