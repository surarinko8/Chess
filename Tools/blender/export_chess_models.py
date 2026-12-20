"""盤のモデルを作り、駒 (原本の .blend) と一緒に FBX へ書き出す。

Blender から呼ぶ (Tools/export-models.sh が呼ぶ):
    blender -b --factory-startup --python Tools/blender/export_chess_models.py -- --source <chess.blend> --out <出力先>

書き出すもの (出力先に置く。やり直すと同じ名前で上書きされる):
    Board.fbx           盤 (8x8 のマス 明暗 2 色 + 枠)
    Pieces/<名前>.fbx   駒 6 種 (Pawn Knight Bishop Rook Queen King)

座標の取り決め (Unity に縮尺 1・回転なしで置いたときの値。docs/decisions/0009):
    - 単位はメートル (Unity の 1 unit)。Y が上。
    - 駒: 台座の底面の中心が原点。底は Y=0、上に伸びる。
    - 盤: マス (file=0, rank=0) の中心が原点。マスの上面が Y=0 (駒がそのまま立てる)。
          マス (file, rank) の中心は (file * SQUARE_SIZE, 0, rank * SQUARE_SIZE)。
          file は +X 方向、rank は +Z 方向に増える。
          (file + rank) が偶数のマスが暗い色 (チェスの a1 が暗い色になる並び)。
"""
import hashlib
import math
import os
import sys

import bpy
import bmesh
from mathutils import Matrix

# ---- 変えられる値 -------------------------------------------------------

# 盤の 1 辺のマス数 (仕様で 8x8 に決定済み)
BOARD_SIZE = 8
# 1 マスの大きさ (m)。駒の台座の直径は 1.0 なので、片側に 0.125 の余白が付く大きさにしてある
SQUARE_SIZE = 1.25
# 枠の幅 (m): マスの外側に付く
FRAME_WIDTH = 0.6
# 枠がマスの上面より高い量 (m)
FRAME_RISE = 0.08
# マス 1 枚の厚み (m): 上面 Y=0 から下
SQUARE_THICKNESS = 0.05
# 盤の厚み (m): マスの上面 (Y=0) から下
BOARD_THICKNESS = 0.3
# マスの色 (RGBA、リニア)
COLOR_DARK = (0.10, 0.06, 0.04, 1.0)
COLOR_LIGHT = (0.78, 0.66, 0.48, 1.0)
COLOR_FRAME = (0.20, 0.11, 0.06, 1.0)

# 駒の名前 (原本の .blend のオブジェクト名と同じ)
PIECE_NAMES = ["Pawn", "Knight", "Bishop", "Rook", "Queen", "King"]

# fix_fbx_timestamp の差し替えが呼ばれた回数 (効いたことの確認用)
PATCH_CALLS = {"header": 0, "hash": 0}

# ---- 本体 ---------------------------------------------------------------


def parse_args():
    """`--` より後ろの引数 (--source, --out) を読む。"""
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = {}
    for i in range(0, len(argv) - 1, 2):
        opts[argv[i]] = argv[i + 1]
    if "--source" not in opts or "--out" not in opts:
        sys.exit("使い方: -- --source <chess.blend> --out <出力先>")
    return os.path.abspath(opts["--source"]), os.path.abspath(opts["--out"])


def make_material(name, color):
    """単色のマテリアルを作る。FBX にはベースカラーが書き出される。"""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.5
    mat.diffuse_color = color
    return mat


def make_box_object(name, boxes, material):
    """直方体 (x0, x1, y0, y1, z0, z1 : Blender 座標) の集まりを 1 つのメッシュにする。

    Blender は Z が上なので、引数の y は Blender の前後、z は高さ。
    """
    bm = bmesh.new()
    for (x0, x1, y0, y1, z0, z1) in boxes:
        res = bmesh.ops.create_cube(bm, size=1.0)
        # create_cube は原点中心の 1 辺 1 の立方体なので、大きさと位置を後から合わせる
        verts = res["verts"]
        bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=verts)
        bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def build_board():
    """盤のオブジェクトを作って返す。Blender 座標: マス (0,0) の中心が原点、上面が Z=0。"""
    s = SQUARE_SIZE
    half = s / 2
    dark, light = [], []
    for file in range(BOARD_SIZE):
        for rank in range(BOARD_SIZE):
            cx, cy = file * s, rank * s
            # マスは薄い板で、上面が Z=0 (駒が立つ高さ)。枠の上面は Z=FRAME_RISE なので、マスは枠より FRAME_RISE だけ低い
            box = (cx - half, cx + half, cy - half, cy + half, -SQUARE_THICKNESS, 0.0)
            (dark if (file + rank) % 2 == 0 else light).append(box)

    lo = -half - FRAME_WIDTH
    hi = (BOARD_SIZE - 1) * s + half + FRAME_WIDTH
    inner_lo = -half
    inner_hi = (BOARD_SIZE - 1) * s + half
    z_top = FRAME_RISE
    z_bot = -BOARD_THICKNESS
    # 枠は 4 本の板 (左右は前後の板の間に収める)
    frame = [
        (lo, hi, lo, inner_lo, z_bot, z_top),
        (lo, hi, inner_hi, hi, z_bot, z_top),
        (lo, inner_lo, inner_lo, inner_hi, z_bot, z_top),
        (inner_hi, hi, inner_lo, inner_hi, z_bot, z_top),
        # マスの下の土台
        (inner_lo, inner_hi, inner_lo, inner_hi, z_bot, -SQUARE_THICKNESS),
    ]

    parts = [
        make_box_object("Squares_Dark", dark, make_material("Board_Dark", COLOR_DARK)),
        make_box_object("Squares_Light", light, make_material("Board_Light", COLOR_LIGHT)),
        make_box_object("Frame", frame, make_material("Board_Frame", COLOR_FRAME)),
    ]
    return parts


def fix_fbx_timestamp():
    """FBX ヘッダーに入る作成日時を固定する。

    Blender は書き出した時刻をファイルに埋め込むので、そのままだと内容が同じでも
    やり直すたびにバイナリが変わり、git の差分が出てしまう。
    """
    import datetime
    import importlib

    fail = "FBX 書き出しの内部が想定と違います: 同じ結果にできません (Blender の版を確認): "
    try:
        module = importlib.import_module("io_scene_fbx.export_fbx_bin")
    except ImportError:
        module = None
        for name, mod in list(sys.modules.items()):
            if name.endswith("io_scene_fbx.export_fbx_bin"):
                module = mod
    if module is None:
        sys.exit(fail + "export_fbx_bin が見つかりません")
    utils = sys.modules.get(module.__name__.rsplit(".", 1)[0] + ".fbx_utils")
    if utils is None or not callable(getattr(module, "fbx_header_elements", None)):
        sys.exit(fail + "fbx_header_elements / fbx_utils がありません")
    # fbx_utils が hash() を使っている前提 (組み込みの hash を見ている)。無ければ差し替えても効かない
    if not hasattr(utils, "_key_to_uuid") or "hash" not in utils._key_to_uuid.__code__.co_names:
        sys.exit(fail + "fbx_utils._key_to_uuid が hash() を使っていません")

    original = module.fbx_header_elements
    fixed_time = datetime.datetime(2000, 1, 1, 0, 0, 0)

    def header_with_fixed_time(root, scene_data, time=None):
        """作成日時に固定の値を渡して、元のヘッダー出力を呼ぶ。"""
        PATCH_CALLS["header"] += 1
        return original(root, scene_data, fixed_time)

    module.fbx_header_elements = header_with_fixed_time

    # FBX 内の ID は組み込みの hash() から作られ、Python の起動ごとに値が変わる。
    # 内容から決まる値に差し替えて、やり直しても同じバイナリにする。
    def stable_hash(key):
        """key の文字列表現から決まる整数を返す (hash() の代わり)。"""
        PATCH_CALLS["hash"] += 1
        digest = hashlib.sha1(repr(key).encode("utf-8")).digest()
        return int.from_bytes(digest[:8], "little")

    utils.hash = stable_hash


def check_patch_applied():
    """fix_fbx_timestamp の差し替えが実際に呼ばれたことを確かめる。呼ばれていなければ止める。"""
    if PATCH_CALLS["header"] == 0 or PATCH_CALLS["hash"] == 0:
        sys.exit("FBX 書き出しの内部が想定と違います: 同じ結果にできません (Blender の版を確認): "
                 "差し替えが使われませんでした %s" % PATCH_CALLS)


def face_unity(obj):
    """メッシュを Z 軸まわりに 180 度回す (export_fbx の軸の説明を参照)。

    オブジェクトの回転ではなくメッシュの頂点を直接動かす。
    オブジェクトの回転にすると、Unity 側のノードに 180 度の回転が残ってしまう。
    """
    obj.data.transform(Matrix.Rotation(math.pi, 4, "Z"))


def export_fbx(objects, path):
    """渡したオブジェクトだけを FBX に書き出す。

    Unity に縮尺 1・回転なしで置けるようにする設定:
    - 軸: Blender の Z 上を Y 上へ変換する。この設定だとノードの回転が 0 のまま取り込まれるが、
      Unity 側では X と Z が反転する (Blender 上の +X、+Y が Unity の -X、-Z になる)。
      そのため書き出す前にメッシュを Z 軸まわりに 180 度回しておき (face_unity)、
      Blender の +X、+Y が Unity の +X、+Z になるようにしている
    - bake_space_transform: 変換をメッシュに焼き込む (これがないと Unity で -90 度回転が残る)
    - apply_unit_scale + global_scale 1: 1 Blender unit = 1 m = Unity の 1 unit
    """
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        global_scale=1.0,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="AUTO",
    )
    print("書き出し:", path)


def main():
    """原本を読み、駒 6 種と盤を FBX に書き出す。引数は parse_args を参照。"""
    source, out = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fix_fbx_timestamp()

    # 原本は読み込むだけ (開いて保存はしない)
    with bpy.data.libraries.load(source, link=False) as (src, dst):
        missing = [n for n in PIECE_NAMES if n not in src.objects]
        if missing:
            sys.exit("原本に駒がありません: %s" % missing)
        dst.objects = list(PIECE_NAMES)

    scene = bpy.context.scene
    for name in PIECE_NAMES:
        obj = bpy.data.objects[name]
        scene.collection.objects.link(obj)
        # 原本では駒を横に並べてあるので、台座の中心を原点に戻す
        obj.location = (0, 0, 0)
        obj.rotation_euler = (0, 0, 0)
        face_unity(obj)
        export_fbx([obj], os.path.join(out, "Pieces", name + ".fbx"))
        scene.collection.objects.unlink(obj)

    board = build_board()
    for part in board:
        face_unity(part)
    export_fbx(board, os.path.join(out, "Board.fbx"))
    check_patch_applied()



if __name__ == "__main__":
    main()
