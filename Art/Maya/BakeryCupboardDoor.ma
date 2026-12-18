//Maya ASCII 2026 scene
//Name: BakeryCupboardDoor.ma
//Last modified: Sat, Dec 19, 2026 06:45:58 AM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "CB7BB29B-48C8-4A44-F048-BCACD805503A";
createNode transform -s -n "persp";
	rename -uid "EBC41C54-4224-5F9A-B8D8-19A524B99224";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 28 21 28 ;
	setAttr ".r" -type "double3" -27.938352729602379 44.999999999999972 -5.172681101354183e-14 ;
createNode camera -s -n "perspShape" -p "persp";
	rename -uid "1226BAA2-43DC-EC52-FC3E-B78B9BAEA39C";
	setAttr -k off ".v" no;
	setAttr ".fl" 34.999999999999993;
	setAttr ".coi" 44.82186966202994;
	setAttr ".imn" -type "string" "persp";
	setAttr ".den" -type "string" "persp_depth";
	setAttr ".man" -type "string" "persp_mask";
	setAttr ".hc" -type "string" "viewSet -p %camera";
createNode transform -s -n "top";
	rename -uid "E1382187-4536-9094-BD47-4CA55D07FB1E";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 1000.1 0 ;
	setAttr ".r" -type "double3" -90 0 0 ;
createNode camera -s -n "topShape" -p "top";
	rename -uid "7EDC1C5C-452E-2210-A01D-E2A7D2C94166";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "top";
	setAttr ".den" -type "string" "top_depth";
	setAttr ".man" -type "string" "top_mask";
	setAttr ".hc" -type "string" "viewSet -t %camera";
	setAttr ".o" yes;
createNode transform -s -n "front";
	rename -uid "C29D03E6-4FDB-7AB5-3309-A6A3153A1094";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 0 1000.1 ;
createNode camera -s -n "frontShape" -p "front";
	rename -uid "E0F19CEE-4440-1192-ACEE-FFAB4557DC10";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "front";
	setAttr ".den" -type "string" "front_depth";
	setAttr ".man" -type "string" "front_mask";
	setAttr ".hc" -type "string" "viewSet -f %camera";
	setAttr ".o" yes;
createNode transform -s -n "side";
	rename -uid "991898DE-4273-8ED5-337A-3E9EF0FA356B";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 1000.1 0 0 ;
	setAttr ".r" -type "double3" 0 90 0 ;
createNode camera -s -n "sideShape" -p "side";
	rename -uid "71E4A967-4743-9F97-866A-52BFA8D57101";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "side";
	setAttr ".den" -type "string" "side_depth";
	setAttr ".man" -type "string" "side_mask";
	setAttr ".hc" -type "string" "viewSet -s %camera";
	setAttr ".o" yes;
createNode transform -n "BakeryCupboardDoor";
	rename -uid "9D70697C-4832-8A77-12C5-FEA09191CA71";
createNode mesh -n "BakeryCupboardDoorShape" -p "BakeryCupboardDoor";
	rename -uid "D0818D24-4288-5F9E-F33D-21A0818979C4";
	setAttr -k off ".v";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 1 "f[0:17]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 3 "f[2]" "f[8]" "f[14]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 3 "f[3]" "f[9]" "f[15]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 3 "f[0]" "f[6]" "f[12]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 3 "f[5]" "f[11]" "f[17]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 3 "f[4]" "f[10]" "f[16]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 3 "f[1]" "f[7]" "f[13]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 72 ".uvst[0].uvsp[0:71]" -type "float2" 0.23583984 0.42675781
		 0.25634766 0.42675781 0.25634766 0.44726563 0.23583984 0.44726563 0.23291016 0.44726563
		 0.21240234 0.44726563 0.21240234 0.42675781 0.23291016 0.42675781 0.25634766 0.44726563
		 0.23583984 0.44726563 0.23583984 0.42675781 0.25634766 0.42675781 0.27978516 0.44726563
		 0.25927734 0.44726563 0.25927734 0.42675781 0.27978516 0.42675781 0.23583984 0.42675781
		 0.25634766 0.42675781 0.25634766 0.44726563 0.23583984 0.44726563 0.23583984 0.42675781
		 0.25634766 0.42675781 0.25634766 0.44726563 0.23583984 0.44726563 0.16552734 0.42675781
		 0.18603516 0.42675781 0.18603516 0.44726563 0.16552734 0.44726563 0.16259766 0.44726563
		 0.14208984 0.44726563 0.14208984 0.42675781 0.16259766 0.42675781 0.18603516 0.44726563
		 0.16552734 0.44726563 0.16552734 0.42675781 0.18603516 0.42675781 0.20947266 0.44726563
		 0.18896484 0.44726563 0.18896484 0.42675781 0.20947266 0.42675781 0.16552734 0.42675781
		 0.18603516 0.42675781 0.18603516 0.44726563 0.16552734 0.44726563 0.16552734 0.42675781
		 0.18603516 0.42675781 0.18603516 0.44726563 0.16552734 0.44726563 0.024902344 0.42675781
		 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344 0.44726563 0.021972656
		 0.44726563 0.0014648438 0.44726563 0.0014648438 0.42675781 0.021972656 0.42675781
		 0.045410156 0.44726563 0.024902344 0.44726563 0.024902344 0.42675781 0.045410156
		 0.42675781 0.068847656 0.44726563 0.048339844 0.44726563 0.048339844 0.42675781 0.068847656
		 0.42675781 0.024902344 0.42675781 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344
		 0.44726563 0.024902344 0.42675781 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344
		 0.44726563;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 24 ".vt[0:23]"  -61 5 2 -1 5 2 -61 195 2 -1 195 2 -61 195 -2
		 -1 195 -2 -61 5 -2 -1 5 -2 -53 60 -1.5 -9 60 -1.5 -53 170 -1.5 -9 170 -1.5 -53 170 -3.5
		 -9 170 -3.5 -53 60 -3.5 -9 60 -3.5 -56 96 -3 -52 96 -3 -56 104 -3 -52 104 -3 -56 104 -7
		 -52 104 -7 -56 96 -7 -52 96 -7;
	setAttr -s 36 ".ed[0:35]"  0 1 0 2 3 0 4 5 0 6 7 0 0 2 0 1 3 0 2 4 0
		 3 5 0 4 6 0 5 7 0 6 0 0 7 1 0 8 9 0 10 11 0 12 13 0 14 15 0 8 10 0 9 11 0 10 12 0
		 11 13 0 12 14 0 13 15 0 14 8 0 15 9 0 16 17 0 18 19 0 20 21 0 22 23 0 16 18 0 17 19 0
		 18 20 0 19 21 0 20 22 0 21 23 0 22 16 0 23 17 0;
	setAttr -s 18 -ch 72 ".fc[0:17]" -type "polyFaces" 
		f 4 0 5 -2 -5
		mu 0 4 0 1 2 3
		f 4 1 7 -3 -7
		mu 0 4 4 5 6 7
		f 4 2 9 -4 -9
		mu 0 4 8 9 10 11
		f 4 3 11 -1 -11
		mu 0 4 12 13 14 15
		f 4 -12 -10 -8 -6
		mu 0 4 16 17 18 19
		f 4 10 4 6 8
		mu 0 4 20 21 22 23
		f 4 12 17 -14 -17
		mu 0 4 24 25 26 27
		f 4 13 19 -15 -19
		mu 0 4 28 29 30 31
		f 4 14 21 -16 -21
		mu 0 4 32 33 34 35
		f 4 15 23 -13 -23
		mu 0 4 36 37 38 39
		f 4 -24 -22 -20 -18
		mu 0 4 40 41 42 43
		f 4 22 16 18 20
		mu 0 4 44 45 46 47
		f 4 24 29 -26 -29
		mu 0 4 48 49 50 51
		f 4 25 31 -27 -31
		mu 0 4 52 53 54 55
		f 4 26 33 -28 -33
		mu 0 4 56 57 58 59
		f 4 27 35 -25 -35
		mu 0 4 60 61 62 63
		f 4 -36 -34 -32 -30
		mu 0 4 64 65 66 67
		f 4 34 28 30 32
		mu 0 4 68 69 70 71;
	setAttr ".cd" -type "dataPolyComponent" Index_Data Edge 0 ;
	setAttr ".cvd" -type "dataPolyComponent" Index_Data Vertex 0 ;
	setAttr ".pd[0]" -type "dataPolyComponent" Index_Data UV 0 ;
	setAttr ".hfd" -type "dataPolyComponent" Index_Data Face 0 ;
	setAttr ".ndt" 0;
createNode lightLinker -s -n "lightLinker1";
	rename -uid "5043E540-4661-2807-1833-B29830F4C0FA";
	setAttr -s 4 ".lnk";
	setAttr -s 4 ".slnk";
createNode displayLayerManager -n "layerManager";
	rename -uid "E7B23081-4219-5BA6-B692-48A9637A56A1";
createNode displayLayer -n "defaultLayer";
	rename -uid "0244CBD2-454A-4913-B3AE-078D2782CF6C";
	setAttr ".ufem" -type "stringArray" 0  ;
createNode renderLayerManager -n "renderLayerManager";
	rename -uid "8C783A8E-4AF5-2920-3B86-329A51933E02";
createNode renderLayer -n "defaultRenderLayer";
	rename -uid "A5586B60-4FF8-55C3-9D44-FBB70CC23C12";
	setAttr ".g" yes;
createNode lambert -n "M_BakeryPaint";
	rename -uid "3ED2AB9E-4D24-C6DC-67BE-C5B84FE61C68";
	setAttr ".c" -type "float3" 1 1 1 ;
createNode shadingEngine -n "M_BakeryPaintSG";
	rename -uid "DB9EE53B-42E0-55DC-C25E-97975A4BA164";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo1";
	rename -uid "A005A01C-46AD-2ED5-29B2-32A913E1647A";
createNode lambert -n "M_WindowWarm";
	rename -uid "00051293-49C9-0E8E-76B3-438F86A2517A";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_WindowWarmSG";
	rename -uid "86259BA1-491F-ADD5-192E-44B9AA921E9B";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo2";
	rename -uid "C7D702B4-4117-8F6F-0DE3-41961A711B2D";
createNode script -n "uiConfigurationScriptNode";
	rename -uid "9720A4E1-4C9E-DA31-A4A8-4B863E8743D7";
	setAttr ".b" -type "string" "// Maya Mel UI Configuration File.\n// No UI generated in batch mode.\n";
	setAttr ".st" 3;
createNode script -n "sceneConfigurationScriptNode";
	rename -uid "FF9E0C5B-4466-BA3A-38FA-3AAC3C50C792";
	setAttr ".b" -type "string" "playbackOptions -min 1 -max 120 -ast 1 -aet 200 ";
	setAttr ".st" 6;
createNode groupId -n "groupId1";
	rename -uid "D436FBFC-400A-C58F-65D5-8C9BF08D8792";
	setAttr ".ihi" 0;
select -ne :time1;
	setAttr ".o" 1;
	setAttr ".unw" 1;
select -ne :hardwareRenderingGlobals;
	setAttr ".otfna" -type "stringArray" 22 "NURBS Curves" "NURBS Surfaces" "Polygons" "Subdiv Surface" "Particles" "Particle Instance" "Fluids" "Strokes" "Image Planes" "UI" "Lights" "Cameras" "Locators" "Joints" "IK Handles" "Deformers" "Motion Trails" "Components" "Hair Systems" "Follicles" "Misc. UI" "Ornaments"  ;
	setAttr ".otfva" -type "Int32Array" 22 0 1 1 1 1 1
		 1 1 1 0 0 0 0 0 0 0 0 0
		 0 0 0 0 ;
	setAttr ".fprt" yes;
	setAttr ".rtfm" 1;
select -ne :renderPartition;
	setAttr -s 4 ".st";
select -ne :renderGlobalsList1;
select -ne :defaultShaderList1;
	setAttr -s 8 ".s";
select -ne :postProcessList1;
	setAttr -s 2 ".p";
select -ne :defaultRenderingList1;
select -ne :standardSurface1;
	setAttr ".bc" -type "float3" 0.40000001 0.40000001 0.40000001 ;
	setAttr ".sr" 0.5;
select -ne :openPBR_shader1;
	setAttr ".bc" -type "float3" 0.40000001 0.40000001 0.40000001 ;
	setAttr ".sr" 0.5;
select -ne :initialShadingGroup;
	setAttr ".ro" yes;
select -ne :initialParticleSE;
	setAttr ".ro" yes;
select -ne :defaultRenderGlobals;
	addAttr -ci true -h true -sn "dss" -ln "defaultSurfaceShader" -dt "string";
	setAttr ".dss" -type "string" "openPBR_shader1";
select -ne :defaultResolution;
	setAttr ".pa" 1;
select -ne :defaultColorMgtGlobals;
	setAttr ".cfe" yes;
	setAttr ".cfp" -type "string" "<MAYA_RESOURCES>/OCIO-configs/Maya2022-default/config.ocio";
	setAttr ".vtn" -type "string" "ACES 1.0 SDR-video (sRGB)";
	setAttr ".vn" -type "string" "ACES 1.0 SDR-video";
	setAttr ".dn" -type "string" "sRGB";
	setAttr ".wsn" -type "string" "ACEScg";
	setAttr ".otn" -type "string" "ACES 1.0 SDR-video (sRGB)";
	setAttr ".potn" -type "string" "ACES 1.0 SDR-video (sRGB)";
select -ne :hardwareRenderGlobals;
	setAttr ".ctrs" 256;
	setAttr ".btrs" 512;
connectAttr "groupId1.id" "BakeryCupboardDoorShape.iog.og[0].gid";
connectAttr "M_BakeryPaintSG.mwc" "BakeryCupboardDoorShape.iog.og[0].gco";
relationship "link" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_BakeryPaintSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_BakeryPaintSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
connectAttr "layerManager.dli[0]" "defaultLayer.id";
connectAttr "renderLayerManager.rlmi[0]" "defaultRenderLayer.rlid";
connectAttr "M_BakeryPaint.oc" "M_BakeryPaintSG.ss";
connectAttr "BakeryCupboardDoorShape.iog.og[0]" "M_BakeryPaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_BakeryPaintSG.gn" -na;
connectAttr "M_BakeryPaintSG.msg" "materialInfo1.sg";
connectAttr "M_WindowWarm.oc" "M_WindowWarmSG.ss";
connectAttr "M_WindowWarmSG.msg" "materialInfo2.sg";
connectAttr "M_BakeryPaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_WindowWarmSG.pa" ":renderPartition.st" -na;
connectAttr "M_BakeryPaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_WindowWarm.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of BakeryCupboardDoor.ma
