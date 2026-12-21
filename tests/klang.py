"""Look for original sounds in the actual field recordings, including their onset and decay."""
from abendlied import RATE, ROOT, references, np, sp, Path, argparse


def decoded(movie):
    raw=sp.check_output(["ffmpeg","-v","error","-i",str(movie),"-vn","-ac","1","-ar",str(RATE),"-f","s16le","-"])
    mix=np.frombuffer(raw,dtype="<i2").astype(float)
    assert np.max(np.abs(mix))<32767
    return mix


def match(mix,ref,clock,start,end,expected=0,pad=620):
    """Align the decoders with the native clip and estimate one source gain."""
    sound=ref[(start-clock)*RATE//60:(end-clock)*RATE//60]
    at=start*RATE//60+expected-pad
    window=mix[at:at+len(sound)+2*pad]
    assert at>=0 and len(window)==len(sound)+2*pad and np.any(sound)
    corr=np.correlate(window,sound,mode="valid")/np.dot(sound,sound)
    index=np.argmax(corr)
    return int(index+expected-pad),float(corr[index])


def wind(group):
    bell,leaves,cap=references(("Glocke","Boee","Hut"))
    for name in ("Windwechsel","Mooskappe"):
        print("Waldrand",name)
        mix=decoded(group/f"{name}.mp4")
        # A ringing bell at the approach, fading into the forest. Once the
        # ridge is reached the next strike in the original sample is absent.
        offset,strong=match(mix,bell,0,4,36)
        weak=match(mix,bell,0,43,82,offset,2)[1]
        quiet=match(mix,bell,0,124,170,offset,2)[1]
        print(f"Glocke   {strong:.3f} → {weak:.3f} → {quiet:.3f}")
        assert strong>.137 and .026<weak<strong*.836 and abs(quiet)<.037
        for t in (0,408):
            drift,volume=match(mix,leaves,76+t,125+t,192+t)
            print(f"Böe      {volume:.3f}    Versatz {drift*1000/RATE:.2f} ms")
            assert volume>.23
            for slot,a,b in (("zu",126,160),("auf",192,231)):
                shift,strength=match(mix,cap,76+t,a+t,b+t)
                print(f"Hut {slot:3}  {strength:.3f}    Versatz {shift*1000/RATE:.2f} ms")
                assert abs(shift-drift)<RATE/60 and strength>.39
    print("WIND_AUDIO_OK")


def home(group):
    bell,*answers=references(("Glocke","Antwort1","Antwort2","Antwort3","Antwort4"))
    for name in ("Ratsplatz","Wechsel"):
        movie=group/f"{name}.mp4"
        print(movie.name)
        mix=decoded(movie)
        log=movie.with_suffix(".log").read_text()
        assert "VICTORY 0 Wolkenschilde bell=2119 t=2119 voice=1" in log
        assert "VICTORY 935 Distelfalken bell=4526 t=4526 voice=3" in log
        assert "HOME_OK" in log and "ERROR" not in log
        for t,voice in ((0,1),(935,3)):
            delay,base=match(mix,bell,t,t+5,t+40)
            assert base>.18
            print(f"Schritt {t:3}  Grundton {base:.3f}  Versatz {delay*1000/RATE:.2f} ms")
            for lo,hi in ((59,110),(177,207)):
                scores=[match(mix,a,t,t+lo,t+hi) for a in answers]
                print(f"Antwort {lo:3}  "+"  ".join(f"{grade:.3f}" for offset,grade in scores))
                for i,(offset,grade) in enumerate(scores,1):
                    if i==voice:
                        assert grade>.22 and abs(offset-delay)<RATE/60
                    else:assert abs(grade)<.095
    print("BELL_AUDIO_OK")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--home",action="store_true")
    cli.add_argument("folder",nargs="?",type=Path)
    opt=cli.parse_args()
    if opt.home:home(opt.folder or ROOT/"captures/mvp/M08/heimkehr")
    else:wind(opt.folder or ROOT/"captures/mvp/M08/wind")
