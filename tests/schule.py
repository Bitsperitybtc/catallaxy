"""Operate the real practice selector without any lesson startup parameters."""
from pathlib import Path
import argparse
import tempfile
import time
from fenster import Window,ephemeral


def run(root,folder,scale,hero):
    def home(win,count):
        win.settings()
        win.click(720+110*scale/100,405+227*scale/100)
        win.wait("CATALLAXY_MENU_READY",count)
    choices=["Free","Master","Bout","Step","Hunt","Aim","Guard","Chain","Breach","Bridge","Choir","Stroll"]
    with Window(root,folder,"Schule",ephemeral(),"--door-log","--ui-scale",str(scale)) as win:
        win.key("Tab")
        win.click(122+122*hero,258)
        who=["Kael","Iven","Liora","Sera"][hero]
        win.wait("DOOR_PICK "+who)
        win.click(276,517)
        win.shot("Warten")
        win.click(444,658)
        win.wait("LESSONS_OPEN "+who)
        win.shot("Buch")
        route=[1,5,8,2,7,9,10,11,3,6,4,0]
        for n,i in enumerate(route):
            if n==0:
                win.key("Down")
                win.key("Return")
            else:
                x,y=420+(i//6)*575,229+(i%6)*80
                win.click(720+(x-720)*scale/100,405+(y-405)*scale/100)
            win.wait("LESSON_READY "+str(i)+" "+choices[i])
            win.shot(choices[i])
            if i==11 and scale==85:
                win.wait("STROLL_OK",timeout=125)
                win.wait("CATALLAXY_MENU_READY",n+2)
            elif i in (5,8,10,11):
                win.key("Escape")
                win.wait("CATALLAXY_MENU_READY",n+2)
            else:
                home(win,n+2)
            win.wait(f"LESSONS_OPEN {who} current={i} slot=Gast1")
        win.shot("WiederDa")
        win.key("Escape")
        win.key("Return")
        win.wait("CATALLAXY_PRACTICE_READY",8)
        win.click(24+(155-24)*scale/100,22+(208-22)*scale/100)
        win.wait("LESSONS_OPEN "+who,len(route)+2)
        win.shot("VomHof")
        # From active practice, borrow Kael and return to the original slot.
        win.click(720+216*scale/100,405+(309-405)*scale/100)
        win.wait("LESSON_READY 7 Chain",2)
        home(win,len(route)+2)
        win.wait(f"LESSONS_OPEN {who} current=7 slot=Gast1",2)
        win.key("Escape")
        win.done()
        lines=[s for s in win.log.read_text().splitlines() if s.startswith("LESSON_READY")]
        assert len(lines)==len(route)+1 and all(f"saved={who} slot=Gast1" in s for s in lines),lines
        assert "CATALLAXY_WORLD_READY" not in win.log.read_text()
        assert not any((root/"data").rglob("*.db"))
        print("LESSONS_OK",who,"12 lessons, slot Guest1, no world writes, scale",scale)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--scale",type=int,default=100)
    cli.add_argument("--hero",type=int,choices=range(4),default=1)
    options=cli.parse_args()
    folder=options.out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-lessons-") as work:
        run(Path(work),folder,options.scale,options.hero)
