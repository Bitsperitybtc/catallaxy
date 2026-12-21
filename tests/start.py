"""Check both ordinary launcher commands and the bare project entry without user arguments."""
import argparse
from pathlib import Path
import tempfile
from fenster import ROOT, GODOT, Window


class Plain(Window):
    width=1280
    height=720

    def command(self):
        # Even when launching without native Godot arguments, never play
        # through a user's audio device. All displays and profiles are private.
        audio=self.root/self.label/"test-alsa.conf"
        audio.write_text("pcm.!default { type null }\n")
        self.env["ALSA_CONFIG_PATH"]=str(audio)
        self.env["PULSE_SERVER"]="unix:"+str(self.root/self.label/"unused")
        if self.label=="Projekt":
            self.env.pop("DOTNET_ROOT",None)
            return [str(checkout/GODOT.relative_to(ROOT)),"--path",str(checkout/"game"),"--audio-driver","Dummy"]
        return [str(checkout/"catallaxy"),*self.flags]


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--checkout",type=Path,default=ROOT)
    options=cli.parse_args()
    checkout=options.checkout.resolve()
    out=options.out.resolve()
    out.mkdir(exist_ok=True,parents=True)
    if any(out.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    for mode,flags in [("Start",[]),("Play",["play"]),("Projekt",[])]:
        with tempfile.TemporaryDirectory(prefix="catallaxy-entry-") as work:
            with Plain(Path(work),out,mode,0,*flags) as win:
                win.shot(mode+"-Menü")
                # No connections to the default port. Select Iven and a
                # purely local training session, then return to the menu.
                win.click(247,258)
                win.click(350,518)
                win.key("Return")
                win.wait("CATALLAXY_PRACTICE_READY")
                win.shot(mode+"-Hof")
                win.back(2)
                win.done()
                msg=win.log.read_text()
                assert "CATALLAXY_WORLD_READY" not in msg and "CATALLAXY_READY" not in msg
            print("ENTRY_OK",mode,"menu -> practice -> menu -> exit")
