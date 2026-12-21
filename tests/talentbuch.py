"""Fresh private display, offline test profile, normal client and local world."""
import argparse
import contextlib
import json
from pathlib import Path
import sqlite3
import tempfile
import time
from fenster import Window,ephemeral,read_world


def owner(root):
    people=read_world(root)["Heroes"]
    assert len(people)==1
    return next(iter(people.values()))


def advance(root,xp):
    # Award a level only between clean exits, in the TemporaryDirectory
    # created below. The server and normal save path own all other changes.
    path=root/"data/godot/app_userdata/Catallaxy/realm.db"
    state=read_world(root)
    assert len(state["Heroes"])==1
    player=next(iter(state["Heroes"].values()))
    assert player["Experience"]<xp
    player["Experience"]=xp
    with contextlib.closing(sqlite3.connect(path)) as db:
        with db:
            cursor=db.execute("update world set body=? where slot=1",(json.dumps(state),))
            assert cursor.rowcount==1


def shape(d):
    return tuple(d["Build"][k] for k in ("A","B","C","First","Second"))


def try_book(root,out):
    with Window(root,out,"Beginn",ephemeral(),"--hero","Iven","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.key("b")
        win.wait("KEY_LAYER Book")
        win.shot("Stufe1")
        win.click(1150,400)
        win.click(1199,685)
        win.key("q")
        win.key("Return")
        win.key("t")
        win.key("h")
        win.key("Escape")
        win.wait("KEY_LAYER Game")
        assert "KEY_WORLD Iven" not in win.log.read_text()
        # Competition grants all points but never changes the adventure.
        win.key("t")
        win.wait("KEY_LAYER War")
        win.click(1037,389)
        win.wait("KEY_LAYER Book",2)
        win.click(1144,380)
        win.click(728,110)
        win.click(654,221)
        win.shot("SechsPunkte")
        win.click(1156,684)
        win.click(851,221)
        win.click(1156,684)
        win.wait("KEY_LAYER War",2)
        win.shot("Wettkampf")
        win.click(1037,389)
        win.wait("KEY_LAYER Book",3)
        win.key("Escape")
        win.wait("KEY_LAYER War",3)
        win.key("Escape")
        win.back(2)
        win.done()
    before=owner(root)
    assert before["Learned"]==0 and shape(before)==(0,0,0,0,1)
    print("READ_ONLY_OK preview at level 1, blocked actions, PvP return, no unlock")
    advance(root,30)
    # First pair. Escape inside confirmation must return to the same draft.
    with Window(root,out,"Lernen",ephemeral(),"--hero","Iven","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.key("b")
        win.wait("KEY_LAYER Book")
        win.click(1147,351)
        win.shot("Stufe2")
        win.click(1184,684)
        win.shot("ErstesPaar")
        win.key("Escape")
        win.shot("NochNicht")
        win.click(1194,680)
        win.click(861,516)
        win.wait("KEY_LAYER Game")
        win.shot("Gelernt")
        win.back(2)
        win.done()
    second=owner(root)
    assert second["Learned"]==48 and shape(second)==(0,0,1,4,5),second
    print("PAIR_OK Iven learned=48",shape(second))
    advance(root,85)
    with Window(root,out,"Erweitern",ephemeral(),"--hero","Iven","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.key("b")
        win.wait("KEY_LAYER Book")
        win.click(300,342)
        win.shot("Behalten")
        win.click(910,106)
        win.click(308,261)
        win.move(117,433)
        win.shot("Technik")
        win.click(1199,682)
        win.shot("EinLernplatz")
        win.click(865,512)
        win.wait("KEY_LAYER Game")
        win.back(2)
        win.done()
    third=owner(root)
    assert third["Learned"]==49 and shape(third)==(2,0,0,0,5),third
    assert third["Pages"][0]==second["Build"]
    print("SINGLE_OK Iven learned=49",shape(third))
    with Window(root,out,"Erinnerung",ephemeral(),"--hero","Iven","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.key("b")
        win.wait("KEY_LAYER Book")
        win.click(1044,111)
        win.shot("Gemerkt")
        win.click(1189,250)
        win.shot("Erinnert")
        win.click(1199,683)
        win.wait("KEY_LAYER Game")
        win.key("b")
        win.wait("KEY_LAYER Book",2)
        win.click(720,405)
        win.click(227,684)
        win.wait("KEY_LAYER Game",2)
        win.back(2)
        win.done()
    last=owner(root)
    assert last["Learned"]==49 and shape(last)==shape(second) and last["Pages"][0]==third["Build"]
    assert last["Versus"]==before["Versus"]
    print("MEMORY_OK restored, discarded and retained all learned techniques",shape(last))
    print("WORLD_BOOK_OK four windows, two temporary XP grants, four clean server exits")


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("out",type=Path)
    args=parser.parse_args()
    args.out.mkdir(parents=True,exist_ok=False)
    with tempfile.TemporaryDirectory(prefix="catallaxy-study-") as root:
        try_book(Path(root),args.out.resolve())
