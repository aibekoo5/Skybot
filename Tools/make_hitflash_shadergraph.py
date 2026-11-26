# Writes Assets/Shaders/CS_HitFlash.shadergraph (Shader Graph, URP Lit).
#
#   BaseColor = lerp(BaseMap * BaseColor, FlashColor, FlashAmount)
#   Emission  = FlashColor * FlashAmount * (Fresnel(power 2) + 0.4)   -> bloom catches the flash
#   Normal    = BumpMap (normal map), Metallic / Smoothness = properties
#
# _FlashAmount / _FlashColor are set per enemy with a MaterialPropertyBlock (EnemyBase, HitFlash),
# so all enemies share one material and nothing is allocated per hit.
# The file is a normal Shader Graph asset: open it in Unity and it shows as a node graph.
#
# usage: python Tools/make_hitflash_shadergraph.py   (run from the project folder)
import json, os, uuid

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Shaders", "CS_HitFlash.shadergraph")
objs = []


def oid():
    return uuid.uuid4().hex


def add(o):
    objs.append(o)
    return o["m_ObjectId"]


def ref(i):
    return {"m_Id": i}


V0 = {"x": 0.0, "y": 0.0, "z": 0.0, "w": 0.0}


def slot(kind, sid, name, out, stage=3, shader_name=None, **extra):
    o = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph." + kind, "m_ObjectId": oid(), "m_Id": sid,
         "m_DisplayName": name, "m_SlotType": 1 if out else 0, "m_Hidden": False,
         "m_ShaderOutputName": shader_name or name, "m_StageCapability": stage}
    o.update(extra)
    return add(o)


def v1(sid, name, out, value=0.0, shader_name=None, stage=3):
    return slot("Vector1MaterialSlot", sid, name, out, stage, shader_name, m_Value=value, m_DefaultValue=value,
                m_Labels=[], m_LiteralMode=False)


def v2(sid, name, out, shader_name=None):
    z = {"x": 0.0, "y": 0.0}
    return slot("Vector2MaterialSlot", sid, name, out, 3, shader_name, m_Value=z, m_DefaultValue=z, m_Labels=[])


def v4(sid, name, out, shader_name=None, stage=3):
    return slot("Vector4MaterialSlot", sid, name, out, stage, shader_name, m_Value=V0, m_DefaultValue=V0, m_Labels=[])


def dynv(sid, name, out, value=None):
    return slot("DynamicVectorMaterialSlot", sid, name, out, 3, None, m_Value=value or V0, m_DefaultValue=V0)


ZERO_M = {f"e{r}{c}": 0.0 for r in range(4) for c in range(4)}
ID_M = {f"e{r}{c}": (1.0 if r == c else 0.0) for r in range(4) for c in range(4)}


def dynval(sid, name, out, fill=0.0):
    val = {k: fill for k in ZERO_M}
    return slot("DynamicValueMaterialSlot", sid, name, out, 3, None, m_Value=val, m_DefaultValue=ID_M)


def node(kind, name, x, y, slots, **extra):
    o = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph." + kind, "m_ObjectId": oid(), "m_Group": ref(""),
         "m_Name": name,
         "m_DrawState": {"m_Expanded": True, "m_Position": {"serializedVersion": "2", "x": float(x), "y": float(y),
                                                             "width": 160.0, "height": 120.0}},
         "m_Slots": [ref(s) for s in slots], "synonyms": [], "m_Precision": 0, "m_PreviewExpanded": False,
         "m_DismissedVersion": 0, "m_PreviewMode": 0, "m_CustomColors": {"m_SerializableColors": []}}
    o.update(extra)
    return add(o)


# ---------- properties (blackboard) ----------
COMMON = {"promotedFromAssetID": "", "promotedFromCategoryName": "", "promotedOrdering": -1, "m_DefaultRefNameVersion": 1,
          "m_GeneratePropertyBlock": True, "m_UseCustomSlotLabel": False, "m_CustomSlotLabel": "",
          "m_DismissedVersion": 0, "m_Precision": 0, "overrideHLSLDeclaration": False, "hlslDeclarationOverride": 0,
          "m_Hidden": False, "m_PerRendererData": False, "m_customAttributes": []}


def prop(kind, ver, display, refname, **extra):
    o = {"m_SGVersion": ver, "m_Type": "UnityEditor.ShaderGraph.Internal." + kind, "m_ObjectId": oid(),
         "m_Guid": {"m_GuidSerialized": str(uuid.uuid4())}}
    o.update(COMMON)
    o.update({"m_Name": display, "m_RefNameGeneratedByDisplayName": display,
              "m_DefaultReferenceName": "_" + display.replace(" ", "_"), "m_OverrideReferenceName": refname})
    o.update(extra)
    return add(o)


NOTEX = {"m_SerializedTexture": "", "m_Guid": ""}
FLOAT_EXTRA = {"m_FloatType": 0, "m_LiteralFloatMode": False, "m_SliderType": 0, "m_SliderPower": 3.0, "m_EnumType": 0,
               "m_CSharpEnumString": "", "m_EnumNames": ["Default"], "m_EnumValues": [0]}

p_basemap = prop("Texture2DShaderProperty", 0, "Base Map", "_BaseMap", m_Value=NOTEX, isMainTexture=True,
                 useTilingAndOffset=False, useTexelSize=True, m_Modifiable=True, m_DefaultType=0)
p_basecol = prop("ColorShaderProperty", 3, "Base Color", "_BaseColor", m_Value={"r": 1.0, "g": 1.0, "b": 1.0, "a": 1.0},
                 isMainColor=True, m_ColorMode=0)
p_bump = prop("Texture2DShaderProperty", 0, "Normal Map", "_BumpMap", m_Value=NOTEX, isMainTexture=False,
              useTilingAndOffset=False, useTexelSize=True, m_Modifiable=True, m_DefaultType=3)
p_metal = prop("Vector1ShaderProperty", 1, "Metallic", "_Metallic", m_Value=0.0, **{**FLOAT_EXTRA, "m_FloatType": 1})
p_smooth = prop("Vector1ShaderProperty", 1, "Smoothness", "_Smoothness", m_Value=0.4, **{**FLOAT_EXTRA, "m_FloatType": 1})
p_fcol = prop("ColorShaderProperty", 3, "Flash Color", "_FlashColor", m_Value={"r": 2.0, "g": 2.0, "b": 2.0, "a": 1.0},
              isMainColor=False, m_ColorMode=1)          # HDR
p_famt = prop("Vector1ShaderProperty", 1, "Flash Amount", "_FlashAmount", m_Value=0.0, **{**FLOAT_EXTRA, "m_FloatType": 1})
props = [p_basemap, p_basecol, p_bump, p_metal, p_smooth, p_fcol, p_famt]


def prop_node(p, kind_slot, x, y, label):
    if kind_slot == "tex":
        s = slot("Texture2DMaterialSlot", 0, label, True, 3, "Out", m_BareResource=False)
    elif kind_slot == "v4":
        s = v4(0, label, True, "Out")
    else:
        s = v1(0, label, True, 0.0, "Out")
    n = node("PropertyNode", "Property", x, y, [s], m_Property=ref(p))
    return n, s


def sample_tex(x, y, normal):
    s_rgba = v4(0, "RGBA", True, stage=2)
    s_r, s_g, s_b, s_a = (v1(i, c, True, stage=2) for i, c in zip((4, 5, 6, 7), "RGBA"))
    s_tex = slot("Texture2DInputMaterialSlot", 1, "Texture", False, 3, m_BareResource=False, m_Texture=NOTEX,
                 m_DefaultType=3 if normal else 0)
    s_uv = slot("UVMaterialSlot", 2, "UV", False, 3, m_Value={"x": 0.0, "y": 0.0}, m_DefaultValue={"x": 0.0, "y": 0.0},
                m_Labels=[], m_Channel=0)
    s_smp = slot("SamplerStateMaterialSlot", 3, "Sampler", False, 3, m_BareResource=False)
    n = node("SampleTexture2DNode", "Sample Texture 2D", x, y, [s_rgba, s_r, s_g, s_b, s_a, s_tex, s_uv, s_smp],
             synonyms=["tex2d"], m_TextureType=1 if normal else 0, m_NormalMapSpace=0, m_EnableGlobalMipBias=True,
             m_MipSamplingMode=0)
    return n, s_tex, s_rgba


edges = []


def link(n_out, sid_out, n_in, sid_in):
    edges.append({"m_OutputSlot": {"m_Node": ref(n_out), "m_SlotId": sid_out},
                  "m_InputSlot": {"m_Node": ref(n_in), "m_SlotId": sid_in}})


# ---------- nodes ----------
n_basemap, _ = prop_node(p_basemap, "tex", -1300, -200, "Base Map")
n_basecol, _ = prop_node(p_basecol, "v4", -1000, 0, "Base Color")
n_bump, _ = prop_node(p_bump, "tex", -1300, 380, "Normal Map")
n_metal, _ = prop_node(p_metal, "v1", -500, 520, "Metallic")
n_smooth, _ = prop_node(p_smooth, "v1", -500, 580, "Smoothness")
n_fcol, _ = prop_node(p_fcol, "v4", -1000, 120, "Flash Color")
n_famt, _ = prop_node(p_famt, "v1", -1000, 200, "Flash Amount")

n_samp, _, _ = sample_tex(-1100, -200, normal=False)
n_nsamp, _, _ = sample_tex(-1100, 380, normal=True)

# albedo = tex * color
n_mul_albedo = node("MultiplyNode", "Multiply", -800, -120,
                    [dynval(0, "A", False), dynval(1, "B", False, 2.0), dynval(2, "Out", True)],
                    synonyms=["multiplication", "times", "x"])
# base = lerp(albedo, flash color, flash amount)
n_lerp = node("LerpNode", "Lerp", -560, -60,
              [dynv(0, "A", False), dynv(1, "B", False, {"x": 1.0, "y": 1.0, "z": 1.0, "w": 1.0}), dynv(2, "T", False),
               dynv(3, "Out", True)], synonyms=["mix", "blend", "linear interpolate"])
# fresnel rim + 0.4 so the whole body glows, the edges glow more
s_fn = slot("NormalMaterialSlot", 0, "Normal", False, 3, m_Value={"x": 0.0, "y": 0.0, "z": 0.0},
            m_DefaultValue={"x": 0.0, "y": 0.0, "z": 0.0}, m_Labels=[], m_Space=2)
s_fv = slot("ViewDirectionMaterialSlot", 1, "View Dir", False, 3, "ViewDir", m_Value={"x": 0.0, "y": 0.0, "z": 0.0},
            m_DefaultValue={"x": 0.0, "y": 0.0, "z": 0.0}, m_Labels=[], m_Space=2)
s_fp = slot("Vector1MaterialSlot", 2, "Power", False, 3, m_Value=2.0, m_DefaultValue=1.0, m_Labels=[])
s_fo = slot("Vector1MaterialSlot", 3, "Out", True, 3, m_Value=0.0, m_DefaultValue=0.0, m_Labels=[])
n_fres = node("FresnelNode", "Fresnel Effect", -800, 300, [s_fn, s_fv, s_fp, s_fo])
n_add = node("AddNode", "Add", -600, 300,
             [dynv(0, "A", False), dynv(1, "B", False, {"x": 0.4, "y": 0.4, "z": 0.4, "w": 0.4}), dynv(2, "Out", True)],
             synonyms=["addition", "sum", "plus"])
n_mul_flash = node("MultiplyNode", "Multiply", -760, 160,
                   [dynval(0, "A", False), dynval(1, "B", False, 2.0), dynval(2, "Out", True)],
                   synonyms=["multiplication", "times", "x"])
n_mul_emis = node("MultiplyNode", "Multiply", -420, 220,
                  [dynval(0, "A", False), dynval(1, "B", False, 2.0), dynval(2, "Out", True)],
                  synonyms=["multiplication", "times", "x"])


# ---------- master blocks ----------
def block(desc, s):
    return add({"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.BlockNode", "m_ObjectId": oid(), "m_Group": ref(""),
                "m_Name": desc,
                "m_DrawState": {"m_Expanded": True, "m_Position": {"serializedVersion": "2", "x": 0.0, "y": 0.0,
                                                                    "width": 0.0, "height": 0.0}},
                "m_Slots": [ref(s)], "synonyms": [], "m_Precision": 0, "m_PreviewExpanded": True, "m_DismissedVersion": 0,
                "m_PreviewMode": 0, "m_CustomColors": {"m_SerializableColors": []}, "m_SerializedDescriptor": desc})


Z3 = {"x": 0.0, "y": 0.0, "z": 0.0}
b_pos = block("VertexDescription.Position", slot("PositionMaterialSlot", 0, "Position", False, 1, m_Value=Z3,
                                                 m_DefaultValue=Z3, m_Labels=[], m_Space=0))
b_vnorm = block("VertexDescription.Normal", slot("NormalMaterialSlot", 0, "Normal", False, 1, m_Value=Z3,
                                                 m_DefaultValue=Z3, m_Labels=[], m_Space=0))
b_vtan = block("VertexDescription.Tangent", slot("TangentMaterialSlot", 0, "Tangent", False, 1, m_Value=Z3,
                                                 m_DefaultValue=Z3, m_Labels=[], m_Space=0))
G = {"x": 0.5, "y": 0.5, "z": 0.5}
b_base = block("SurfaceDescription.BaseColor", slot("ColorRGBMaterialSlot", 0, "Base Color", False, 2, "BaseColor",
                                                    m_Value=G, m_DefaultValue=G, m_Labels=[], m_ColorMode=0,
                                                    m_DefaultColor={"r": 0.5, "g": 0.5, "b": 0.5, "a": 1.0}))
b_nts = block("SurfaceDescription.NormalTS", slot("NormalMaterialSlot", 0, "Normal (Tangent Space)", False, 2, "NormalTS",
                                                  m_Value=Z3, m_DefaultValue=Z3, m_Labels=[], m_Space=3))
b_met = block("SurfaceDescription.Metallic", v1(0, "Metallic", False, 0.0, stage=2))
b_smo = block("SurfaceDescription.Smoothness", v1(0, "Smoothness", False, 0.5, stage=2))
b_emi = block("SurfaceDescription.Emission", slot("ColorRGBMaterialSlot", 0, "Emission", False, 2, m_Value=Z3,
                                                  m_DefaultValue=Z3, m_Labels=[], m_ColorMode=1,
                                                  m_DefaultColor={"r": 0.0, "g": 0.0, "b": 0.0, "a": 1.0}))
b_occ = block("SurfaceDescription.Occlusion", v1(0, "Ambient Occlusion", False, 1.0, "Occlusion", stage=2))
b_alpha = block("SurfaceDescription.Alpha", v1(0, "Alpha", False, 1.0, stage=2))

# ---------- edges ----------
link(n_basemap, 0, n_samp, 1)
link(n_samp, 0, n_mul_albedo, 0)
link(n_basecol, 0, n_mul_albedo, 1)
link(n_mul_albedo, 2, n_lerp, 0)
link(n_fcol, 0, n_lerp, 1)
link(n_famt, 0, n_lerp, 2)
link(n_lerp, 3, b_base, 0)

link(n_fcol, 0, n_mul_flash, 0)
link(n_famt, 0, n_mul_flash, 1)
link(n_fres, 3, n_add, 0)
link(n_mul_flash, 2, n_mul_emis, 0)
link(n_add, 2, n_mul_emis, 1)
link(n_mul_emis, 2, b_emi, 0)

link(n_bump, 0, n_nsamp, 1)
link(n_nsamp, 0, b_nts, 0)
link(n_metal, 0, b_met, 0)
link(n_smooth, 0, b_smo, 0)

# ---------- target + graph ----------
sub = add({"m_SGVersion": 2, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget",
           "m_ObjectId": oid(), "m_WorkflowMode": 1, "m_NormalDropOffSpace": 0, "m_ClearCoat": False,
           "m_BlendModePreserveSpecular": True})
target = add({"m_SGVersion": 1, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget",
              "m_ObjectId": oid(), "m_Datas": [], "m_ActiveSubTarget": ref(sub), "m_AllowMaterialOverride": False,
              "m_SurfaceType": 0, "m_ZTestMode": 4, "m_ZWriteControl": 0, "m_AlphaMode": 0, "m_RenderFace": 2,
              "m_AlphaClip": False, "m_CastShadows": True, "m_ReceiveShadows": True, "m_DisableTint": False,
              "m_Sort3DAs2DCompatible": False, "m_AdditionalMotionVectorMode": 0, "m_AlembicMotionVectors": False,
              "m_SupportsLODCrossFade": False, "m_CustomEditorGUI": "", "m_SupportVFX": False})
cat = add({"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.CategoryData", "m_ObjectId": oid(), "m_Name": "",
           "m_ChildObjectList": [ref(p) for p in props]})

node_types = ("PropertyNode", "SampleTexture2DNode", "MultiplyNode", "LerpNode", "FresnelNode", "AddNode", "BlockNode")
nodes = [o["m_ObjectId"] for o in objs if o["m_Type"].split(".")[-1] in node_types]
graph = {"m_SGVersion": 3, "m_Type": "UnityEditor.ShaderGraph.GraphData", "m_ObjectId": oid(),
         "m_Properties": [ref(p) for p in props], "m_Keywords": [], "m_Dropdowns": [], "m_CategoryData": [ref(cat)],
         "m_Nodes": [ref(n) for n in nodes], "m_GroupDatas": [], "m_StickyNoteDatas": [], "m_Edges": edges,
         "m_VertexContext": {"m_Position": {"x": 0.0, "y": 0.0}, "m_Blocks": [ref(b_pos), ref(b_vnorm), ref(b_vtan)]},
         "m_FragmentContext": {"m_Position": {"x": 0.0, "y": 200.0},
                               "m_Blocks": [ref(b) for b in (b_base, b_nts, b_met, b_smo, b_emi, b_occ, b_alpha)]},
         "m_PreviewData": {"serializedMesh": {"m_SerializedMesh": "{\"mesh\":{\"instanceID\":0}}", "m_Guid": ""},
                           "preventRotation": False},
         "m_Path": "Cloud Strike", "m_GraphPrecision": 1, "m_PreviewMode": 2, "m_OutputNode": ref(""), "m_SubDatas": [],
         "m_ActiveTargets": [ref(target)]}

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(graph, indent=4))
    for o in objs:
        f.write("\n\n" + json.dumps(o, indent=4))
    f.write("\n\n")
print("wrote", os.path.abspath(OUT), len(objs) + 1, "objects")
