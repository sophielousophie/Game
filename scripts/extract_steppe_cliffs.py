"""Convert the supplied cliff pack to Unity mesh data, retaining its original palette."""
import json
import struct
from pathlib import Path
import numpy as np

root = Path(__file__).resolve().parents[1]
blob = (root / '3d_assets/free_lowpoly_steppe_cliffs_asset_pack.glb').read_bytes()
length = struct.unpack_from('<I', blob, 12)[0]
doc = json.loads(blob[20:20 + length])
binary = blob[28 + length:]
folder = root / 'Assets/Art/Level2/SteppeCliffs'
folder.mkdir(parents=True, exist_ok=True)

def read(index):
    a = doc['accessors'][index]
    view = doc['bufferViews'][a['bufferView']]
    width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
    dtype = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]
    item = np.dtype(dtype).itemsize
    return np.ndarray((a['count'], width), dtype=dtype, buffer=binary,
                      offset=view.get('byteOffset', 0) + a.get('byteOffset', 0),
                      strides=(view.get('byteStride', item * width), item)).copy()

parts = []
def visit(index, parent):
    node = doc['nodes'][index]
    matrix = parent @ np.array(node.get('matrix', np.eye(4).flatten(order='F').tolist())).reshape((4, 4), order='F')
    if 'mesh' in node:
        for primitive in doc['meshes'][node['mesh']]['primitives']:
            p = read(primitive['attributes']['POSITION'])
            p = (matrix @ np.column_stack((p, np.ones(len(p)))).T).T[:, :3]
            p[:, 2] *= -1
            low, high = p.min(axis=0), p.max(axis=0)
            p -= np.array([(low[0]+high[0])/2, low[1], (low[2]+high[2])/2])
            p *= 10 / (high[1] - low[1])
            normals = read(primitive['attributes']['NORMAL']) @ np.linalg.inv(matrix[:3, :3])
            normals[:, 2] *= -1
            normals /= np.linalg.norm(normals, axis=1)[:, None]
            triangles = read(primitive['indices']).reshape((-1, 3))[:, [0, 2, 1]]
            uv = read(primitive['attributes']['TEXCOORD_0'])
            uv[:, 1] = 1 - uv[:, 1]  # glTF texture origin is top-left; Unity uses bottom-left.
            parts.append(dict(name=f'Cliff_{node["mesh"]:02}', vertices=p.flatten().tolist(),
                              normals=normals.flatten().tolist(), uv=uv.flatten().tolist(),
                              triangles=triangles.flatten().tolist()))
            print(parts[-1]['name'], 'size', np.round(p.max(axis=0)-p.min(axis=0), 2))
    for child in node.get('children', []):
        visit(child, matrix)

for node in doc['scenes'][doc.get('scene', 0)]['nodes']:
    visit(node, np.eye(4))
(folder / 'CliffGeometry.json').write_text(json.dumps(dict(parts=parts), separators=(',', ':')))
view = doc['bufferViews'][doc['images'][0]['bufferView']]
start = view.get('byteOffset', 0)
(folder / 'OriginalPalette.png').write_bytes(binary[start:start+view['byteLength']])
(folder / 'Attribution.txt').write_text(
    '[FREE] Lowpoly Steppe Cliffs [Asset pack] by SimplePolygon\n'
    'https://sketchfab.com/SimplePolygon\n'
    'CC BY-ND 4.0: https://creativecommons.org/licenses/by-nd/4.0/\n'
    'Source: https://sketchfab.com/3d-models/free-lowpoly-steppe-cliffs-asset-pack-d99809be865b46019fea07c1f70ea3d5\n'
    'Original mesh topology, normals, UVs and palette retained; coordinate/format conversion for Unity.\n'
    'Vegetation is placed as separate scene objects.\n')
