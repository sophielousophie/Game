"""Convert supplied GLBs to native Unity mesh recipes; retain source palette and credits.

Each prop has a centred XZ pivot, base Y=0 and height=1. Original topology is
preserved. The contact sheets help identify the anonymously named pond props.
"""
import json
import struct
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
PACKS = {
    'Layered': 'free_layered_cliffs.glb',
    'Pines': 'free_lowpoly_pine_trees_3d_models.glb',
    'Pond': 'free_lowpoly_small_pond_asset_pack.glb',
}


def convert(pack, filename):
    blob = (ROOT / '3d_assets' / filename).read_bytes()
    length = struct.unpack_from('<I', blob, 12)[0]
    doc = json.loads(blob[20:20 + length])
    binary = blob[28 + length:]
    folder = ROOT / 'Assets/Art/Level2/CoastalNature' / pack
    folder.mkdir(parents=True, exist_ok=True)
    extras = doc['asset'].get('extras', {})
    (folder / 'Attribution.txt').write_text(json.dumps(extras, indent=2) +
        '\nSource file: ' + filename + '\nCoordinate/format conversion, original mesh topology and palette retained.\n', encoding='utf-8')
    view = doc['bufferViews'][doc['images'][0]['bufferView']]
    start = view.get('byteOffset', 0)
    (folder / 'Palette.png').write_bytes(binary[start:start + view['byteLength']])
    palette = Image.open(folder / 'Palette.png').convert('RGB')
    # Some GLBs use KHR_materials_pbrSpecularGlossiness rather than metallic.
    (folder / 'SourceMetadata.json').write_text(json.dumps(doc['asset'], indent=2))

    def read(index):
        a = doc['accessors'][index]
        v = doc['bufferViews'][a['bufferView']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        dtype = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]
        size = np.dtype(dtype).itemsize
        return np.ndarray((a['count'], width), dtype=dtype, buffer=binary,
                          offset=v.get('byteOffset', 0) + a.get('byteOffset', 0),
                          strides=(v.get('byteStride', size * width), size)).copy()

    parts = []
    def visit(index, parent):
        n = doc['nodes'][index]
        if 'matrix' in n:
            local = np.array(n['matrix']).reshape((4, 4), order='F')
        else:
            x, y, z, w = n.get('rotation', [0, 0, 0, 1])
            r = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                          [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                          [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
            local = np.eye(4)
            local[:3, :3] = r @ np.diag(n.get('scale', [1, 1, 1]))
            local[:3, 3] = n.get('translation', [0, 0, 0])
        matrix = parent @ local
        if 'mesh' in n:
            for primitive in doc['meshes'][n['mesh']]['primitives']:
                p = read(primitive['attributes']['POSITION'])
                p = (matrix @ np.column_stack((p, np.ones(len(p)))).T).T[:, :3]
                p[:, 2] *= -1
                low, high = p.min(axis=0), p.max(axis=0)
                size = high-low
                p -= [(low[0]+high[0])/2, low[1], (low[2]+high[2])/2]
                p /= max(size[1], .0001)
                normals = read(primitive['attributes']['NORMAL']) @ np.linalg.inv(matrix[:3, :3])
                normals[:, 2] *= -1
                normals /= np.maximum(np.linalg.norm(normals, axis=1)[:, None], .00001)
                tri = read(primitive['indices']).reshape((-1, 3))[:, [0, 2, 1]]
                uv = read(primitive['attributes']['TEXCOORD_0'])
                uv[:, 1] = 1 - uv[:, 1]
                parts.append(dict(name=f'{pack}_{len(parts):02}', sourceName=n['name'],
                    vertices=p.flatten().tolist(), normals=normals.flatten().tolist(),
                    uv=uv.flatten().tolist(), triangles=tri.flatten().tolist()))
                print(pack, len(parts)-1, n['name'], 'aspect', np.round(p.max(axis=0)-p.min(axis=0), 2))
        for child in n.get('children', []):
            visit(child, matrix)
    for node in doc['scenes'][doc.get('scene', 0)]['nodes']:
        visit(node, np.eye(4))
    (folder / 'Geometry.json').write_text(json.dumps(dict(parts=parts), separators=(',', ':')))
    # Small offline inventory, not an edited source texture.
    sheet = Image.new('RGB', (1000, ((len(parts)+4)//5)*220), '#233239')
    for i, part in enumerate(parts):
        v = np.array(part['vertices']).reshape(-1, 3)
        uv = np.array(part['uv']).reshape(-1, 2)
        tri = np.array(part['triangles']).reshape(-1, 3)
        sx = v[:, 0]*.86 + v[:, 2]*.50
        sy = -v[:, 1] + v[:, 0]*.22 - v[:, 2]*.38
        proj = np.column_stack((sx, sy))
        proj -= (proj.min(axis=0)+proj.max(axis=0))/2
        proj *= min(180/max(np.ptp(sx), .01), 180/max(np.ptp(sy), .01))
        proj += [100+(i%5)*200, 100+(i//5)*220]
        draw = ImageDraw.Draw(sheet)
        depth = (v[:, 2]*.86-v[:, 0]*.50+v[:, 1]*.35)
        for t in tri[np.argsort(depth[tri].mean(axis=1))[::-1]]:
            texture_uv = uv[t].mean(axis=0)
            color = palette.getpixel((int(texture_uv[0]*(palette.width-1))%palette.width,
                                      int((1-texture_uv[1])*(palette.height-1))%palette.height))
            normal = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]])
            normal /= max(np.linalg.norm(normal), 1e-8)
            shade = .70+.30*max(0, normal @ np.array([-.4, .8, -.45]))
            draw.polygon([tuple(p) for p in proj[t]], fill=tuple(int(c*shade) for c in color))
        draw.text((8+(i%5)*200, 200+(i//5)*220), part['name'], fill='white')
    out = ROOT / 'Logs' / f'{pack}_inventory.png'
    out.parent.mkdir(exist_ok=True)
    sheet.save(out)


if __name__ == '__main__':
    for pack, filename in PACKS.items():
        convert(pack, filename)
