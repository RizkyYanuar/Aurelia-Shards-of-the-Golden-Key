import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _env_common as env


from math import sin, cos, pi, tau

R = env.DOOR_OPENING_WIDTH/2
H = env.DOOR_OPENING_HEIGHT


def diamond(part, x, y, z, w, h, depth, kind):
    part.prism([(x-w,z),(x,z+h),(x+w,z),(x,z-h)],
               depth, kind, .003, y)


def ring(part, x, y, z):
    points, faces = [], []
    for i in range(16):
        a = tau*i/16
        for j in range(6):
            b = tau*j/6
            radius = .089+.017*cos(b)
            points.append((x+radius*cos(a), y+.017*sin(b), z+radius*sin(a)))
            p = i*6+j
            q = i*6+(j+1)%6
            faces.append((p,q,(q+6)%96,(p+6)%96))
    part.solid(points, faces, env.GOLD)


def leaf(side, label):
    name = "DaunPintu_"+label
    door = env.Parts(name, (-side*R,0,0))
    w, h = 1.18, 3.15
    mid = h/2+.035
    for i in range(6):
        door.box((side*(i+.5)*w/6,0,mid),(w/6,.12,h),env.WOOD,.008)
    for face in (-1,1):
        for z in (.31, .52, 1.84, 2.78, 2.99):
            door.box((side*.54,face*.07,z),(1.08,.035,.095),env.IRON,.009)
            diamond(door,side*1.055,face*.07,z,.098,.08,.037,env.IRON)
            for x in (.095,.32,.54,.76,1.055):
                diamond(door,side*x,face*.091,z,.022,.022,.017,env.GOLD)
        x = side*.96
        diamond(door,x,face*.075,1.40,.125,.215,.042,env.IRON)
        diamond(door,x,face*.113,1.43,.045,.061,.066,env.GOLD)
        ring(door,x,face*.135,1.345)
    env.collider(name, (side*w/2,0,mid), (w,.12,h), door.finish())


def generate():
    frame = env.Parts("KusenPintu")
    width, height = env.TILE_SIZE, env.WALL_HEIGHT
    for sign, label in ((-1,"Kiri"),(1,"Kanan")):
        a,b = sorted((sign*(R+.26), sign*width/2))
        env.masonry(frame,a,b)
        x = sign*(R+.13)
        for low, high, d in [(0,.22,.5),(.22,.4,.47),(.4,1.81,.44),
                             (1.81,1.94,.48),(1.94,3.02,.44),(3.02,H,.5)]:
            frame.box((x,0,(low+high)/2),(.26,d,high-low))
        env.collider("Kusen_"+label,(sign*(width/2+R)/2,0,height/2),
                     (width/2-R,.5,height),frame.obj)
        leaf(-sign,label)
    frame.box((0,0,.012),(2*R,.5,.024),env.TRIM,.007)
    frame.box((0,0,(H+4.1)/2),(2.92,.31,4.1-H),env.WALL)
    for low, high, d in [(4.1,4.2,.445),(4.2,4.35,.47),(4.35,4.5,.5)]:
        frame.box((0,0,(low+high)/2),(2.92,d,high-low))
    frame.box((0,0,H+.06),(2*R,.39,.12))
    def arc(angle, outer):
        return ((R+.26*outer)*cos(angle), H+(.56+.29*outer)*sin(angle))
    for i in range(15):
        a, b = pi*(i+.012)/15, pi*(i+.988)/15
        frame.prism([arc(a,0),arc(a,1),arc(b,1),arc(b,0)], .49 if i==7 else .44)
    rune = env.Parts("IndikatorRune", (0,0,3.87))
    for side in (-1,1):
        diamond(frame,0,side*.245,3.87,.154,.205,.038,env.IRON)
        diamond(frame,0,side*.266,3.87,.108,.158,.024,env.GOLD)
        diamond(rune,0,side*.28,0,.075,.122,.018,env.RUNE)
    rune.finish()
    env.collider("Kusen_Atas",(0,0,(H+height)/2),(2*R,.5,height-H),frame.finish())


def main():
    return env.build("pintu_ruangan", generate, (2.8,-9,2.3))


if __name__ == "__main__":
    main()
