#!/usr/bin/env python3
"""Independent shader source compile audit (NOT Unity shader import or Play Mode).

Usage:
  UNITY_EDITOR_ROOT=/path/to/Unity/Editor python3 Tests/compile_shadow_shaders.py
  python3 Tests/compile_shadow_shaders.py --unity-editor /.../Editor --glslang /.../glslangValidator

Requires Python3, cpp and glslangValidator (glslang 15.2 tested).
Compiles the project's actual CG programs against unchanged Unity CGIncludes
with desktop, GLES3, Vulkan, instancing, direct-map and screen shadow variants.
Only the HLSLcc precision-spelled resource aliases are normalized for the
external translator; macros are expanded by cpp from actual installed includes.
All intermediate HLSL and SPIR-V files live in a TemporaryDirectory. This
cannot validate Unity's shader variant stripping, runtime renderer bindings,
actual Android GPU output, or frame time.
"""
import argparse, os, re, shutil, struct, subprocess, sys
from pathlib import Path
from tempfile import TemporaryDirectory

ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/"Assets"/"Art"
GLES=("SHADER_API_GLES3","Texture2D_float=Texture2D")
VULKAN=("SHADER_API_VULKAN","Texture2D_float=Texture2D")
DESKTOP=("SHADER_API_D3D11",)
DIRECT=("SHADOWS_SCREEN","UNITY_NO_SCREENSPACE_SHADOWS")
FORWARD={
 "desktop-screen":DESKTOP+("SHADOWS_SCREEN",),
 "desktop-none":DESKTOP,
 "desktop-instanced":DESKTOP+("SHADOWS_SCREEN","INSTANCING_ON"),
 "gles3-direct":GLES+DIRECT,
 "gles3-direct-half":GLES+DIRECT+("UNITY_HALF_PRECISION_FRAGMENT_SHADER_REGISTERS",),
 "gles3-direct-instanced":GLES+DIRECT+("INSTANCING_ON",),
 "gles3-none":GLES,
 "vulkan-screen":VULKAN+("SHADOWS_SCREEN",),
 "vulkan-direct":VULKAN+DIRECT,
 "vulkan-direct-half":VULKAN+DIRECT+("UNITY_HALF_PRECISION_FRAGMENT_SHADER_REGISTERS",),
 "vulkan-none":VULKAN,
}
CASTER={
 "desktop-depth-instanced":DESKTOP+("SHADOWS_DEPTH","INSTANCING_ON"),
 "gles3-depth":GLES+("SHADOWS_DEPTH",),
 "gles3-depth-instanced":GLES+("SHADOWS_DEPTH","INSTANCING_ON"),
 "vulkan-depth":VULKAN+("SHADOWS_DEPTH",),
 "vulkan-depth-instanced":VULKAN+("SHADOWS_DEPTH","INSTANCING_ON"),
 "gles3-cube":GLES+("SHADOWS_CUBE",),
}
SKY={"desktop":DESKTOP,"gles3":GLES,"vulkan":VULKAN}
LAVA={api+"-"+fog:defs+(() if fog=="none" else (fog,))
      for api,defs in SKY.items() for fog in ("none","FOG_LINEAR","FOG_EXP","FOG_EXP2")}

def run(cmd):
    proc=subprocess.run(cmd,capture_output=True,text=True)
    if proc.returncode:
        raise RuntimeError(f"command failed ({proc.returncode}): {' '.join(map(str,cmd))}\n{proc.stdout}{proc.stderr}")
    return proc.stdout

def spirv_shadow_graph(path):
    # SPIR-V opcodes: sample Dref implicit/explicit 89/90, label 248,
    # selection merge 247, branch 249, branch conditional 250. This verifies
    # the 1/4 instructions are in mutually exclusive control-flow blocks AND
    # that glslang emitted the requested DontFlatten branch hint (mask 2).
    words=struct.unpack("<"+"I"*(path.stat().st_size//4),path.read_bytes())
    if words[0]!=0x07230203:raise AssertionError("not a SPIR-V binary")
    ptr,count=5,0;label=None;graph={}
    while ptr<len(words):
        length,opcode=words[ptr]>>16,words[ptr]&65535
        if length<1:raise AssertionError("invalid SPIR-V instruction")
        args=words[ptr+1:ptr+length]
        if opcode==248:
            label=args[0];graph[label]={"samples":0,"targets":(),"dont_flatten":False}
        elif opcode in (89,90):
            count+=1
            if label is not None:graph[label]["samples"]+=1
        elif opcode==247 and label is not None:
            graph[label]["dont_flatten"]=bool(args[1]&2)
        elif opcode==249 and label is not None:
            graph[label]["targets"]=tuple(args)
        elif opcode==250 and label is not None:
            graph[label]["targets"]=tuple(args[1:3])
        ptr+=length
    if ptr!=len(words):raise AssertionError("truncated SPIR-V")
    return count,graph

def check_direct_branch(graph,name):
    blocks={label:body for label,body in graph.items() if body["samples"]}
    if sorted(x["samples"] for x in blocks.values())!=[1,4]:
        raise AssertionError(f"{name}: 1 fallback and 4 tap must be in distinct blocks")
    if len({x["targets"] for x in blocks.values()})!=1:
        raise AssertionError(f"{name}: compare blocks do not converge to the same exit")
    if not any(len(body["targets"])==2 and set(body["targets"])==set(blocks) and body["dont_flatten"]
               for body in graph.values()):
        raise AssertionError(f"{name}: expected mutually exclusive, DontFlatten PCF/fallback branch")

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity-editor",default=os.environ.get("UNITY_EDITOR_ROOT"))
    parser.add_argument("--glslang",default=shutil.which("glslangValidator") or shutil.which("glslang"))
    parser.add_argument("--cpp",default=shutil.which("cpp"))
    args=parser.parse_args()
    if not args.unity_editor:parser.error("--unity-editor or UNITY_EDITOR_ROOT is required")
    if not args.glslang or not args.cpp:parser.error("glslangValidator and cpp are required (or specify paths)")
    u=Path(args.unity_editor).resolve()
    for candidate in (u/"Data"/"Resources"/"CGIncludes",u/"Contents"/"CGIncludes",u/"CGIncludes"):
        if (candidate/"UnityCG.cginc").is_file() and (candidate/"AutoLight.cginc").is_file():break
    else:parser.error("Unable to find official Unity CGIncludes")
    include=candidate
    print(run([args.glslang,"--version"]).splitlines()[0])
    count=0;direct_count=0;no_shadow_count=0
    with TemporaryDirectory(prefix="neon-shader-audit-") as work:
        work=Path(work)
        for name,cases_list in (("TransitEnamel",(FORWARD,CASTER)),("SolarHero",(FORWARD,CASTER)),("Dusk",(SKY,)),("CanyonLava",(LAVA,))):
            text=(SRC/(name+".shader")).read_text()
            programs=re.findall(r"\bCGPROGRAM\b(.*?)\bENDCG\b",text,re.S)
            if len(programs)!=len(cases_list):raise AssertionError(f"Pass-count changed for {name}: {len(programs)}")
            for idx,(code,cases) in enumerate(zip(programs,cases_list)):
                caster=idx==1
                entry=("shadowVert","shadowFrag") if caster else ("vert","frag")
                code="\n".join(l for l in code.splitlines() if not l.strip().startswith("#pragma"))
                raw=work/(name+f"-{idx}.hlsl");raw.write_text(code)
                for variant,defs in cases.items():
                    base=name+(("-caster-" if caster else "-forward-") if len(programs)>1 else "-")+variant
                    target="35" if "INSTANCING_ON" in defs else "30"
                    define=["-D"+x+("" if "=" in x else "=1") for x in defs]
                    if name in ("TransitEnamel","SolarHero"):
                        define+=["-DUNITY_PASS_"+("SHADOWCASTER" if caster else "FORWARDBASE")+"=1"]
                        if not caster:define+=["-DDIRECTIONAL=1"]
                    source=run([args.cpp,"-P","-undef","-x","c","-I"+str(include),"-I"+str(SRC),"-DSHADER_TARGET="+target,*define,str(raw)])
                    hlsl=work/(base+".hlsl");hlsl.write_text(source)
                    if "INSTANCING_ON" in defs and "SV_InstanceID" not in source:
                        raise AssertionError(f"Instancing not expanded in {base}")
                    for stage,e in zip(("vert","frag"),entry):
                        binary=work/(base+"."+stage+".spv")
                        run([args.glslang,"-D","-V","--hlsl-dx9-compatible","--auto-map-bindings","--auto-map-locations","-S",stage,"-e",e,str(hlsl),"-o",str(binary)])
                        count+=1
                        if stage=="frag" and name in ("TransitEnamel","SolarHero") and not caster:
                            taps,graph=spirv_shadow_graph(binary)
                            if "UNITY_NO_SCREENSPACE_SHADOWS" in defs:
                                # 5 instructions total, 1 OR 4 at runtime under the
                                # valid-texel/edge branch, never one plus four.
                                if taps!=5:raise AssertionError(f"{base}: expected 1 fallback + 4 PCF compare instructions, got {taps}")
                                check_direct_branch(graph,base)
                                if "if(_NXRealShadows>.5 && _NXUltra>.5)" not in source:raise AssertionError("missing both profile gates")
                                direct_count+=1
                            elif "SHADOWS_SCREEN" not in defs:
                                if taps!=0:raise AssertionError(f"{base}: unexpected depth compare on no-shadow variant")
                                no_shadow_count+=1
                        print("PASS",base,stage,(binary.stat().st_size),"bytes")
    print(f"PASS: {count} HLSL-to-SPIR-V stage/variant compiles; {direct_count} direct native-compare fragments (1 fallback OR 4 PCF taps in mutually exclusive DontFlatten blocks), {no_shadow_count} non-shadow fragments (0 compare instructions).")
    print("LIMIT: no Unity shader import, built-player stripping, Android GPU output or FPS measured by this harness.")

if __name__=="__main__":
    main()
