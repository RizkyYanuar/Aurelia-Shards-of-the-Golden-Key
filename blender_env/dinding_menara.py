import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _env_common as env


def generate():
    wall = env.Parts("DindingMenara")
    w, h = env.TILE_SIZE, env.WALL_HEIGHT
    env.masonry(wall, -w/2, w/2)
    wall.finish()
    env.collider("DindingMenara_col", (0,0,h/2), (w,env.WALL_THICKNESS,h))


def main():
    return env.build("dinding_menara", generate, (4,-8,2.6))


if __name__ == "__main__":
    main()
