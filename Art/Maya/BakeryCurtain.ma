//Maya ASCII 2026 scene
//Name: BakeryCurtain.ma
//Last modified: Sat, Dec 19, 2026 10:46:48 PM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "E359405B-42BB-E0D0-7DA7-1EB4257786DE";
createNode transform -s -n "persp";
	rename -uid "C1DDD96A-492A-0E97-2FFB-A581405F1876";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 28 21 28 ;
	setAttr ".r" -type "double3" -27.938352729602379 44.999999999999972 -5.172681101354183e-14 ;
createNode camera -s -n "perspShape" -p "persp";
	rename -uid "53CA39B3-4012-FCA5-0E63-0C963A08E191";
	setAttr -k off ".v" no;
	setAttr ".fl" 34.999999999999993;
	setAttr ".coi" 44.82186966202994;
	setAttr ".imn" -type "string" "persp";
	setAttr ".den" -type "string" "persp_depth";
	setAttr ".man" -type "string" "persp_mask";
	setAttr ".hc" -type "string" "viewSet -p %camera";
createNode transform -s -n "top";
	rename -uid "7C4C6F91-4B4F-EB09-F907-82B9689578C4";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 1000.1 0 ;
	setAttr ".r" -type "double3" -90 0 0 ;
createNode camera -s -n "topShape" -p "top";
	rename -uid "9CC198AE-4101-9CDB-9A20-139109738C9F";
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
	rename -uid "7CDC8BE5-4E90-4981-D797-9D9C9890D6C4";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 0 1000.1 ;
createNode camera -s -n "frontShape" -p "front";
	rename -uid "4B6E66D2-4BDB-67FC-3152-5B956FF01122";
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
	rename -uid "A638483D-4F20-3BFD-457E-279AA96C459D";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 1000.1 0 0 ;
	setAttr ".r" -type "double3" 0 90 0 ;
createNode camera -s -n "sideShape" -p "side";
	rename -uid "EB6F8D1B-4B0F-4B42-112B-298F859CB191";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "side";
	setAttr ".den" -type "string" "side_depth";
	setAttr ".man" -type "string" "side_mask";
	setAttr ".hc" -type "string" "viewSet -s %camera";
	setAttr ".o" yes;
createNode transform -n "BakeryCurtain";
	rename -uid "2638490C-4645-D671-C3F9-69BDAAA5BC0F";
createNode mesh -n "BakeryCurtainShape" -p "BakeryCurtain";
	rename -uid "62CD906D-48D3-1924-99B1-F786AE71F6D2";
	setAttr -k off ".v";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 1 "f[0:47]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 8 "f[2]" "f[8]" "f[14]" "f[20]" "f[26]" "f[32]" "f[38]" "f[44]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 8 "f[3]" "f[9]" "f[15]" "f[21]" "f[27]" "f[33]" "f[39]" "f[45]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 8 "f[0]" "f[6]" "f[12]" "f[18]" "f[24]" "f[30]" "f[36]" "f[42]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 8 "f[5]" "f[11]" "f[17]" "f[23]" "f[29]" "f[35]" "f[41]" "f[47]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 8 "f[4]" "f[10]" "f[16]" "f[22]" "f[28]" "f[34]" "f[40]" "f[46]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 8 "f[1]" "f[7]" "f[13]" "f[19]" "f[25]" "f[31]" "f[37]" "f[43]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 192 ".uvst[0].uvsp[0:191]" -type "float2" 0.024902344 0.42675781
		 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344 0.44726563 0.021972656
		 0.44726563 0.0014648438 0.44726563 0.0014648438 0.42675781 0.021972656 0.42675781
		 0.045410156 0.44726563 0.024902344 0.44726563 0.024902344 0.42675781 0.045410156
		 0.42675781 0.068847656 0.44726563 0.048339844 0.44726563 0.048339844 0.42675781 0.068847656
		 0.42675781 0.024902344 0.42675781 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344
		 0.44726563 0.024902344 0.42675781 0.045410156 0.42675781 0.045410156 0.44726563 0.024902344
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37353516 0.44726563 0.35302734 0.44726563 0.35302734 0.42675781 0.37353516
		 0.42675781 0.39697266 0.44726563 0.37646484 0.44726563 0.37646484 0.42675781 0.39697266
		 0.42675781 0.42041016 0.44726563 0.39990234 0.44726563 0.39990234 0.42675781 0.42041016
		 0.42675781 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58447266 0.44726563 0.56396484 0.44726563 0.56396484 0.42675781 0.58447266
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.63134766 0.44726563 0.61083984 0.44726563 0.61083984 0.42675781 0.63134766
		 0.42675781 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37353516 0.44726563 0.35302734 0.44726563 0.35302734 0.42675781 0.37353516
		 0.42675781 0.39697266 0.44726563 0.37646484 0.44726563 0.37646484 0.42675781 0.39697266
		 0.42675781 0.42041016 0.44726563 0.39990234 0.44726563 0.39990234 0.42675781 0.42041016
		 0.42675781 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58447266 0.44726563 0.56396484 0.44726563 0.56396484 0.42675781 0.58447266
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.63134766 0.44726563 0.61083984 0.44726563 0.61083984 0.42675781 0.63134766
		 0.42675781 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37353516 0.44726563 0.35302734 0.44726563 0.35302734 0.42675781 0.37353516
		 0.42675781 0.39697266 0.44726563 0.37646484 0.44726563 0.37646484 0.42675781 0.39697266
		 0.42675781 0.42041016 0.44726563 0.39990234 0.44726563 0.39990234 0.42675781 0.42041016
		 0.42675781 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58447266 0.44726563 0.56396484 0.44726563 0.56396484 0.42675781 0.58447266
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.63134766 0.44726563 0.61083984 0.44726563 0.61083984 0.42675781 0.63134766
		 0.42675781 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.58740234 0.42675781 0.60791016 0.42675781 0.60791016 0.44726563 0.58740234
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37353516 0.44726563 0.35302734 0.44726563 0.35302734 0.42675781 0.37353516
		 0.42675781 0.39697266 0.44726563 0.37646484 0.44726563 0.37646484 0.42675781 0.39697266
		 0.42675781 0.42041016 0.44726563 0.39990234 0.44726563 0.39990234 0.42675781 0.42041016
		 0.42675781 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563 0.37646484 0.42675781 0.39697266 0.42675781 0.39697266 0.44726563 0.37646484
		 0.44726563;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 64 ".vt[0:63]"  -70 -2 2 70 -2 2 -70 2 2 70 2 2 -70 2 -2
		 70 2 -2 -70 -2 -2 70 -2 -2 49.5 -210 1.5 70.5 -210 1.5 49.5 0 1.5 70.5 0 1.5 49.5 0 -1.5
		 70.5 0 -1.5 49.5 -210 -1.5 70.5 -210 -1.5 29.5 -210 3.5 50.5 -210 3.5 29.5 0 3.5
		 50.5 0 3.5 29.5 0 0.5 50.5 0 0.5 29.5 -210 0.5 50.5 -210 0.5 9.5 -210 1.5 30.5 -210 1.5
		 9.5 0 1.5 30.5 0 1.5 9.5 0 -1.5 30.5 0 -1.5 9.5 -210 -1.5 30.5 -210 -1.5 -10.5 -210 3.5
		 10.5 -210 3.5 -10.5 0 3.5 10.5 0 3.5 -10.5 0 0.5 10.5 0 0.5 -10.5 -210 0.5 10.5 -210 0.5
		 -30.5 -210 1.5 -9.5 -210 1.5 -30.5 0 1.5 -9.5 0 1.5 -30.5 0 -1.5 -9.5 0 -1.5 -30.5 -210 -1.5
		 -9.5 -210 -1.5 -50.5 -210 3.5 -29.5 -210 3.5 -50.5 0 3.5 -29.5 0 3.5 -50.5 0 0.5
		 -29.5 0 0.5 -50.5 -210 0.5 -29.5 -210 0.5 -70.5 -210 1.5 -49.5 -210 1.5 -70.5 0 1.5
		 -49.5 0 1.5 -70.5 0 -1.5 -49.5 0 -1.5 -70.5 -210 -1.5 -49.5 -210 -1.5;
	setAttr -s 96 ".ed[0:95]"  0 1 0 2 3 0 4 5 0 6 7 0 0 2 0 1 3 0 2 4 0
		 3 5 0 4 6 0 5 7 0 6 0 0 7 1 0 8 9 0 10 11 0 12 13 0 14 15 0 8 10 0 9 11 0 10 12 0
		 11 13 0 12 14 0 13 15 0 14 8 0 15 9 0 16 17 0 18 19 0 20 21 0 22 23 0 16 18 0 17 19 0
		 18 20 0 19 21 0 20 22 0 21 23 0 22 16 0 23 17 0 24 25 0 26 27 0 28 29 0 30 31 0 24 26 0
		 25 27 0 26 28 0 27 29 0 28 30 0 29 31 0 30 24 0 31 25 0 32 33 0 34 35 0 36 37 0 38 39 0
		 32 34 0 33 35 0 34 36 0 35 37 0 36 38 0 37 39 0 38 32 0 39 33 0 40 41 0 42 43 0 44 45 0
		 46 47 0 40 42 0 41 43 0 42 44 0 43 45 0 44 46 0 45 47 0 46 40 0 47 41 0 48 49 0 50 51 0
		 52 53 0 54 55 0 48 50 0 49 51 0 50 52 0 51 53 0 52 54 0 53 55 0 54 48 0 55 49 0 56 57 0
		 58 59 0 60 61 0 62 63 0 56 58 0 57 59 0 58 60 0 59 61 0 60 62 0 61 63 0 62 56 0 63 57 0;
	setAttr -s 48 -ch 192 ".fc[0:47]" -type "polyFaces" 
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
		mu 0 4 68 69 70 71
		f 4 36 41 -38 -41
		mu 0 4 72 73 74 75
		f 4 37 43 -39 -43
		mu 0 4 76 77 78 79
		f 4 38 45 -40 -45
		mu 0 4 80 81 82 83
		f 4 39 47 -37 -47
		mu 0 4 84 85 86 87
		f 4 -48 -46 -44 -42
		mu 0 4 88 89 90 91
		f 4 46 40 42 44
		mu 0 4 92 93 94 95
		f 4 48 53 -50 -53
		mu 0 4 96 97 98 99
		f 4 49 55 -51 -55
		mu 0 4 100 101 102 103
		f 4 50 57 -52 -57
		mu 0 4 104 105 106 107
		f 4 51 59 -49 -59
		mu 0 4 108 109 110 111
		f 4 -60 -58 -56 -54
		mu 0 4 112 113 114 115
		f 4 58 52 54 56
		mu 0 4 116 117 118 119
		f 4 60 65 -62 -65
		mu 0 4 120 121 122 123
		f 4 61 67 -63 -67
		mu 0 4 124 125 126 127
		f 4 62 69 -64 -69
		mu 0 4 128 129 130 131
		f 4 63 71 -61 -71
		mu 0 4 132 133 134 135
		f 4 -72 -70 -68 -66
		mu 0 4 136 137 138 139
		f 4 70 64 66 68
		mu 0 4 140 141 142 143
		f 4 72 77 -74 -77
		mu 0 4 144 145 146 147
		f 4 73 79 -75 -79
		mu 0 4 148 149 150 151
		f 4 74 81 -76 -81
		mu 0 4 152 153 154 155
		f 4 75 83 -73 -83
		mu 0 4 156 157 158 159
		f 4 -84 -82 -80 -78
		mu 0 4 160 161 162 163
		f 4 82 76 78 80
		mu 0 4 164 165 166 167
		f 4 84 89 -86 -89
		mu 0 4 168 169 170 171
		f 4 85 91 -87 -91
		mu 0 4 172 173 174 175
		f 4 86 93 -88 -93
		mu 0 4 176 177 178 179
		f 4 87 95 -85 -95
		mu 0 4 180 181 182 183
		f 4 -96 -94 -92 -90
		mu 0 4 184 185 186 187
		f 4 94 88 90 92
		mu 0 4 188 189 190 191;
	setAttr ".cd" -type "dataPolyComponent" Index_Data Edge 0 ;
	setAttr ".cvd" -type "dataPolyComponent" Index_Data Vertex 0 ;
	setAttr ".pd[0]" -type "dataPolyComponent" Index_Data UV 0 ;
	setAttr ".hfd" -type "dataPolyComponent" Index_Data Face 0 ;
	setAttr ".ndt" 0;
createNode lightLinker -s -n "lightLinker1";
	rename -uid "F8D740BE-47E5-B170-1EBA-20919B522DE5";
	setAttr -s 4 ".lnk";
	setAttr -s 4 ".slnk";
createNode displayLayerManager -n "layerManager";
	rename -uid "7E4AF45D-4502-9D8F-10DC-67A395A22C75";
createNode displayLayer -n "defaultLayer";
	rename -uid "BDA6DDC6-4376-AB47-FC70-DDB286177B6E";
	setAttr ".ufem" -type "stringArray" 0  ;
createNode renderLayerManager -n "renderLayerManager";
	rename -uid "1D7B3372-4494-1961-077D-A0A73D172AC4";
createNode renderLayer -n "defaultRenderLayer";
	rename -uid "2BC74883-4FB8-6146-5F0B-B38E032FDA1C";
	setAttr ".g" yes;
createNode lambert -n "M_BakeryPaint";
	rename -uid "2819CFC4-454C-6A61-0198-EEAFD0BE89C7";
	setAttr ".c" -type "float3" 1 1 1 ;
createNode shadingEngine -n "M_BakeryPaintSG";
	rename -uid "3CBBC554-4B9A-A4AD-DA11-2EBAD9E2E4CD";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo1";
	rename -uid "CD1AC5E8-4B26-C629-E33D-3293C2715B51";
createNode lambert -n "M_WindowWarm";
	rename -uid "AA0F669B-4C76-7B31-E2D7-908DCFC230D5";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_WindowWarmSG";
	rename -uid "283B308A-4926-8FA8-6851-14825B18C316";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo2";
	rename -uid "4377C10E-4623-B4A0-A69F-029C78AD847B";
createNode script -n "uiConfigurationScriptNode";
	rename -uid "C170B59A-4757-D1FE-8955-A2A37A9A8C81";
	setAttr ".b" -type "string" "// Maya Mel UI Configuration File.\n// No UI generated in batch mode.\n";
	setAttr ".st" 3;
createNode script -n "sceneConfigurationScriptNode";
	rename -uid "1B37B0B6-40F0-6764-8A54-1CA6C1EBB3ED";
	setAttr ".b" -type "string" "playbackOptions -min 1 -max 120 -ast 1 -aet 200 ";
	setAttr ".st" 6;
createNode groupId -n "groupId1";
	rename -uid "A6F312DE-4A3C-18D0-10EC-AF95A60003D3";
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
connectAttr "groupId1.id" "BakeryCurtainShape.iog.og[0].gid";
connectAttr "M_BakeryPaintSG.mwc" "BakeryCurtainShape.iog.og[0].gco";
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
connectAttr "BakeryCurtainShape.iog.og[0]" "M_BakeryPaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_BakeryPaintSG.gn" -na;
connectAttr "M_BakeryPaintSG.msg" "materialInfo1.sg";
connectAttr "M_WindowWarm.oc" "M_WindowWarmSG.ss";
connectAttr "M_WindowWarmSG.msg" "materialInfo2.sg";
connectAttr "M_BakeryPaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_WindowWarmSG.pa" ":renderPartition.st" -na;
connectAttr "M_BakeryPaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_WindowWarm.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of BakeryCurtain.ma
