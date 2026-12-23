"""Controlled SYNTHETIC TSV fixtures only, not authentic capture files or PNGs."""
import csv
from pathlib import Path
from tempfile import TemporaryDirectory
import validate_stage3 as qa

ZONES={
 "06-solar-marina":("Солнечная бухта","Аврора",40,0),
 "07-solar-greenhouses":("Солнечная бухта","Аврора",152,1),
 "08-solar-viaduct":("Солнечная бухта","Аврора",268,2),
 "09-night-station":("Ночной экспресс","Гелиос",6,0),
 "10-night-plaza":("Ночной экспресс","Гелиос",134,1),
 "11-night-port":("Ночной экспресс","Гелиос",263,2)
}
def write(path,order,bad_chapter=False,bad_quality=False,bad_pause=False):
    with path.open("w",encoding="utf-8",newline="") as f:
        writer=csv.writer(f,delimiter="\t")
        writer.writerow(qa.MANIFEST_FIELDS)
        for name in order:
            m,h,d,c=ZONES.get(name,("Солнечная бухта","Аврора",0,0))
            if bad_chapter and name=="10-night-plaza":c=2
            phase="Paused" if name in ("03-pause","03-balanced-pause") else "Running"
            quality="Balanced" if name=="03-balanced-pause" and not bad_quality else "Ultra"
            if bad_pause and name=="03-balanced-pause":d+=1
            writer.writerow([name+".png",m,h,phase,str(d),0,c,d+10,quality,"SyntheticFixtureDevice"])
def rejected(path,label):
    try:
        qa.verify_manifest(path)
    except AssertionError:
        print("PASS: rejects "+label)
    else:
        raise AssertionError("incorrectly accepted "+label)
with TemporaryDirectory(prefix="nx-manifest-only-fixture-") as tmp:
    path=Path(tmp)/"synthetic.tsv"
    write(path,qa.PROOF_CAPTURE_ORDER);qa.verify_manifest(path)
    print("PASS: correct synthetic chronological TSV accepted")
    write(path,qa.PROOF_NAMES);rejected(path,"workflow display order instead of chronology")
    write(path,(*qa.PROOF_CAPTURE_ORDER[:-1],qa.PROOF_CAPTURE_ORDER[-2]));rejected(path,"duplicate/missing capture")
    write(path,qa.PROOF_CAPTURE_ORDER,bad_chapter=True);rejected(path,"incorrect chapter at a zone checkpoint")
    write(path,qa.PROOF_CAPTURE_ORDER,bad_quality=True);rejected(path,"Balanced pause wrongly labelled Ultra")
    write(path,qa.PROOF_CAPTURE_ORDER,bad_pause=True);rejected(path,"distance drift across preset switch")
print("No Unity Player, screenshot, PNG, or capture provenance produced or claimed.")
