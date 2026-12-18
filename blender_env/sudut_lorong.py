import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _env_common as env


def generate():
    corner = env.Parts("SudutLorong")
    end, r, h = env.TILE_SIZE/2, .35, env.WALL_HEIGHT
    for swap, name in enumerate(("A","B")):
        env.masonry(corner, .28, end, bool(swap))
        m = (r+end)/2
        env.collider("SudutLorong_"+name, (0 if swap else m,m if swap else 0,h/2),
                     (end-r,env.WALL_THICKNESS,h), swap=bool(swap))
    for bottom, top, width in [(0,.18,.70),(.18,.53,.65),(.53,.65,.69),
                               (.65,1.81,.59),(1.81,1.94,.66),(1.94,3.96,.59),
                               (3.96,4.1,.63),(4.1,4.2,.66),(4.2,4.5,.70)]:
        corner.box((0,0,(bottom+top)/2),(width,width,top-bottom),env.TRIM,.026)
    corner.finish()
    env.collider("SudutLorong_Pilar", (0,0,h/2), (2*r,2*r,h))


def main():
    return env.build("sudut_lorong", generate, (6,7,4))


if __name__ == "__main__":
    main()
