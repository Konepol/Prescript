//Maya ASCII 2026 scene
//Name: Bench.ma
//Last modified: Sat, Dec 19, 2026 03:52:32 AM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "44CB0B09-4FC5-9F9C-9543-86B6A63FD2F1";
createNode transform -s -n "persp";
	rename -uid "471B54EC-4F8D-E9A8-9064-7BA9FBA30F8A";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 28 21 28 ;
	setAttr ".r" -type "double3" -27.938352729602379 44.999999999999972 -5.172681101354183e-14 ;
createNode camera -s -n "perspShape" -p "persp";
	rename -uid "6AFE0BDE-4A66-DFC1-3C9B-BB856095FC6B";
	setAttr -k off ".v" no;
	setAttr ".fl" 34.999999999999993;
	setAttr ".coi" 44.82186966202994;
	setAttr ".imn" -type "string" "persp";
	setAttr ".den" -type "string" "persp_depth";
	setAttr ".man" -type "string" "persp_mask";
	setAttr ".hc" -type "string" "viewSet -p %camera";
createNode transform -s -n "top";
	rename -uid "80488094-4174-FCC2-F444-B3AC40E5345B";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 1000.1 0 ;
	setAttr ".r" -type "double3" -90 0 0 ;
createNode camera -s -n "topShape" -p "top";
	rename -uid "D3957571-41C0-07F6-F6C8-17A6B7841341";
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
	rename -uid "077C9554-48E7-B0DC-0938-B99F3B29B69E";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 0 1000.1 ;
createNode camera -s -n "frontShape" -p "front";
	rename -uid "9A952718-4269-C476-619B-54BE4B9DA725";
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
	rename -uid "539257EA-45C3-7408-BDF1-D1A178697618";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 1000.1 0 0 ;
	setAttr ".r" -type "double3" 0 90 0 ;
createNode camera -s -n "sideShape" -p "side";
	rename -uid "9BC82960-4519-4301-B74F-678C7B3743A9";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "side";
	setAttr ".den" -type "string" "side_depth";
	setAttr ".man" -type "string" "side_mask";
	setAttr ".hc" -type "string" "viewSet -s %camera";
	setAttr ".o" yes;
createNode transform -n "Bench";
	rename -uid "EA010582-4C58-C22A-81F5-81AEEC3F77BA";
createNode mesh -n "BenchShape" -p "Bench";
	rename -uid "A2BBC9AF-4E56-A5BE-B2B2-70AEB89B31D3";
	setAttr -k off ".v";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 1 "f[0:77]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 13 "f[2]" "f[8]" "f[14]" "f[20]" "f[26]" "f[32]" "f[38]" "f[44]" "f[50]" "f[56]" "f[62]" "f[68]" "f[74]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 13 "f[3]" "f[9]" "f[15]" "f[21]" "f[27]" "f[33]" "f[39]" "f[45]" "f[51]" "f[57]" "f[63]" "f[69]" "f[75]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 13 "f[0]" "f[6]" "f[12]" "f[18]" "f[24]" "f[30]" "f[36]" "f[42]" "f[48]" "f[54]" "f[60]" "f[66]" "f[72]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 13 "f[5]" "f[11]" "f[17]" "f[23]" "f[29]" "f[35]" "f[41]" "f[47]" "f[53]" "f[59]" "f[65]" "f[71]" "f[77]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 13 "f[4]" "f[10]" "f[16]" "f[22]" "f[28]" "f[34]" "f[40]" "f[46]" "f[52]" "f[58]" "f[64]" "f[70]" "f[76]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 13 "f[1]" "f[7]" "f[13]" "f[19]" "f[25]" "f[31]" "f[37]" "f[43]" "f[49]" "f[55]" "f[61]" "f[67]" "f[73]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 312 ".uvst[0].uvsp";
	setAttr ".uvst[0].uvsp[0:249]" -type "float2" 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.21582031 0.94238281 0.16699219
		 0.94238281 0.16699219 0.89355469 0.21582031 0.89355469 0.27050781 0.94238281 0.22167969
		 0.94238281 0.22167969 0.89355469 0.27050781 0.89355469 0.32519531 0.94238281 0.27636719
		 0.94238281 0.27636719 0.89355469 0.32519531 0.89355469 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.21582031 0.94238281 0.16699219
		 0.94238281 0.16699219 0.89355469 0.21582031 0.89355469 0.27050781 0.94238281 0.22167969
		 0.94238281 0.22167969 0.89355469 0.27050781 0.89355469 0.32519531 0.94238281 0.27636719
		 0.94238281 0.27636719 0.89355469 0.32519531 0.89355469 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.21582031 0.94238281 0.16699219
		 0.94238281 0.16699219 0.89355469 0.21582031 0.89355469 0.27050781 0.94238281 0.22167969
		 0.94238281 0.22167969 0.89355469 0.27050781 0.89355469 0.32519531 0.94238281 0.27636719
		 0.94238281 0.27636719 0.89355469 0.32519531 0.89355469 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.21582031 0.94238281 0.16699219
		 0.94238281 0.16699219 0.89355469 0.21582031 0.89355469 0.27050781 0.94238281 0.22167969
		 0.94238281 0.22167969 0.89355469 0.27050781 0.89355469 0.32519531 0.94238281 0.27636719
		 0.94238281 0.27636719 0.89355469 0.32519531 0.89355469 0.22167969 0.89561623 0.25031272
		 0.89355469 0.27050781 0.94032127 0.2418748 0.94238281 0.2418748 0.89355469 0.27050781
		 0.89561623 0.25031272 0.94238281 0.22167969 0.94032127 0.22167969 0.89355469 0.27050781
		 0.89355469 0.27050781 0.94238281 0.22167969 0.94238281 0.21582031 0.94238281 0.16699219
		 0.94238281 0.16699219 0.89355469 0.21582031 0.89355469 0.27050781 0.94238281 0.22167969
		 0.94238281 0.22167969 0.89355469 0.27050781 0.89355469 0.32519531 0.94238281 0.27636719
		 0.94238281 0.27636719 0.89355469 0.32519531 0.89355469 0.22167969 0.89561623 0.25031272
		 0.89355469 0.27050781 0.94032127 0.2418748 0.94238281 0.2418748 0.89355469 0.27050781
		 0.89561623 0.25031272 0.94238281 0.22167969 0.94032127 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031 0.54980469 0.94824219 0.59863281 0.94824219 0.65332031 0.99707031 0.60449219
		 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031 0.54980469 0.94824219 0.59863281 0.94824219 0.65332031 0.99707031 0.60449219
		 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219 0.54980469 0.94871587 0.56150317
		 0.94824219 0.59863281 0.99659663 0.58693433 0.99707031 0.58693433 0.94824219 0.59863281
		 0.94871587 0.56150317 0.99707031 0.54980469 0.99659663 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031 0.54980469 0.94824219 0.59863281 0.94824219 0.65332031 0.99707031 0.60449219
		 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031 0.54980469 0.94824219 0.59863281 0.94824219 0.65332031 0.99707031 0.60449219
		 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031 0.54980469 0.94824219 0.59863281 0.94824219 0.65332031 0.99707031 0.60449219
		 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219 0.54980469 0.94871587 0.56150317
		 0.94824219 0.59863281 0.99659663 0.58693433 0.99707031 0.58693433 0.94824219 0.59863281
		 0.94871587 0.56150317 0.99707031 0.54980469 0.99659663 0.54980469 0.94824219 0.59863281
		 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031 0.54394531 0.99707031 0.49511719
		 0.99707031 0.49511719 0.94824219 0.54394531 0.94824219 0.59863281 0.99707031 0.54980469
		 0.99707031;
	setAttr ".uvst[0].uvsp[250:311]" 0.54980469 0.94824219 0.59863281 0.94824219
		 0.65332031 0.99707031 0.60449219 0.99707031 0.60449219 0.94824219 0.65332031 0.94824219
		 0.54980469 0.94824219 0.59863281 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031
		 0.54980469 0.94824219 0.59863281 0.94824219 0.59863281 0.99707031 0.54980469 0.99707031
		 0.38574219 0.94824219 0.43457031 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031
		 0.37988281 0.99707031 0.33105469 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219
		 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219
		 0.48925781 0.99707031 0.44042969 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219
		 0.38574219 0.94824219 0.43457031 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031
		 0.38574219 0.94824219 0.43457031 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031
		 0.38574219 0.89355469 0.43457031 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281
		 0.37988281 0.92906272 0.33889872 0.94238281 0.33105469 0.90687478 0.37203878 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.48141378 0.94238281 0.44042969 0.92906272 0.44827372 0.89355469 0.48925781 0.90687478
		 0.38574219 0.89355469 0.43457031 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281
		 0.38574219 0.89355469 0.43457031 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 104 ".vt[0:103]"  -85 43 -9 85 43 -9 -85 47 -9 85 47 -9 -85 47 -21
		 85 47 -21 -85 43 -21 85 43 -21 -85 43 6 85 43 6 -85 47 6 85 47 6 -85 47 -6 85 47 -6
		 -85 43 -6 85 43 -6 -85 43 21 85 43 21 -85 47 21 85 47 21 -85 47 9 85 47 9 -85 43 9
		 85 43 9 -85 64.35162354 29.51910019 85 64.35162354 29.51910019 -85 76.16931915 27.43532181
		 85 76.16931915 27.43532181 -85 75.64837646 24.48089981 85 75.64837646 24.48089981
		 -85 63.83068085 26.56467819 85 63.83068085 26.56467819 -85 81.35162354 29.51910019
		 85 81.35162354 29.51910019 -85 93.16931915 27.43532181 85 93.16931915 27.43532181
		 -85 92.64837646 24.48089981 85 92.64837646 24.48089981 -85 80.83068085 26.56467819
		 85 80.83068085 26.56467819 67.5 -0.5 -12.5 72.5 -0.5 -12.5 67.5 44.5 -12.5 72.5 44.5 -12.5
		 67.5 44.5 -17.5 72.5 44.5 -17.5 67.5 -0.5 -17.5 72.5 -0.5 -17.5 67.5 1.11777115 32.2761879
		 72.5 1.11777115 32.2761879 67.5 89.75047302 16.64785004 72.5 89.75047302 16.64785004
		 67.5 88.88223267 11.72381306 72.5 88.88223267 11.72381306 67.5 0.24953079 27.35214806
		 72.5 0.24953079 27.35214806 67.5 58 27 72.5 58 27 67.5 62 27 72.5 62 27 67.5 62 -23
		 72.5 62 -23 67.5 58 -23 72.5 58 -23 -72.5 -0.5 -12.5 -67.5 -0.5 -12.5 -72.5 44.5 -12.5
		 -67.5 44.5 -12.5 -72.5 44.5 -17.5 -67.5 44.5 -17.5 -72.5 -0.5 -17.5 -67.5 -0.5 -17.5
		 -72.5 1.11777115 32.2761879 -67.5 1.11777115 32.2761879 -72.5 89.75047302 16.64785004
		 -67.5 89.75047302 16.64785004 -72.5 88.88223267 11.72381306 -67.5 88.88223267 11.72381306
		 -72.5 0.24953079 27.35214806 -67.5 0.24953079 27.35214806 -72.5 58 27 -67.5 58 27
		 -72.5 62 27 -67.5 62 27 -72.5 62 -23 -67.5 62 -23 -72.5 58 -23 -67.5 58 -23 -50 42.95000076 6.25
		 -20 42.95000076 6.25 -50 47.45000076 6.25 -20 47.45000076 6.25 -50 47.45000076 -6.25
		 -20 47.45000076 -6.25 -50 42.95000076 -6.25 -20 42.95000076 -6.25 19.8610611 47 2.54473972
		 53.66846466 47 11.60340595 19.8610611 49 2.54473972 53.66846466 49 11.60340595 26.33153534 49 -21.603405
		 60.1389389 49 -12.54473972 26.33153534 47 -21.603405 60.1389389 47 -12.54473972;
	setAttr -s 156 ".ed[0:155]"  0 1 0 2 3 0 4 5 0 6 7 0 0 2 0 1 3 0 2 4 0
		 3 5 0 4 6 0 5 7 0 6 0 0 7 1 0 8 9 0 10 11 0 12 13 0 14 15 0 8 10 0 9 11 0 10 12 0
		 11 13 0 12 14 0 13 15 0 14 8 0 15 9 0 16 17 0 18 19 0 20 21 0 22 23 0 16 18 0 17 19 0
		 18 20 0 19 21 0 20 22 0 21 23 0 22 16 0 23 17 0 24 25 0 26 27 0 28 29 0 30 31 0 24 26 0
		 25 27 0 26 28 0 27 29 0 28 30 0 29 31 0 30 24 0 31 25 0 32 33 0 34 35 0 36 37 0 38 39 0
		 32 34 0 33 35 0 34 36 0 35 37 0 36 38 0 37 39 0 38 32 0 39 33 0 40 41 0 42 43 0 44 45 0
		 46 47 0 40 42 0 41 43 0 42 44 0 43 45 0 44 46 0 45 47 0 46 40 0 47 41 0 48 49 0 50 51 0
		 52 53 0 54 55 0 48 50 0 49 51 0 50 52 0 51 53 0 52 54 0 53 55 0 54 48 0 55 49 0 56 57 0
		 58 59 0 60 61 0 62 63 0 56 58 0 57 59 0 58 60 0 59 61 0 60 62 0 61 63 0 62 56 0 63 57 0
		 64 65 0 66 67 0 68 69 0 70 71 0 64 66 0 65 67 0 66 68 0 67 69 0 68 70 0 69 71 0 70 64 0
		 71 65 0 72 73 0 74 75 0 76 77 0 78 79 0 72 74 0 73 75 0 74 76 0 75 77 0 76 78 0 77 79 0
		 78 72 0 79 73 0 80 81 0 82 83 0 84 85 0 86 87 0 80 82 0 81 83 0 82 84 0 83 85 0 84 86 0
		 85 87 0 86 80 0 87 81 0 88 89 0 90 91 0 92 93 0 94 95 0 88 90 0 89 91 0 90 92 0 91 93 0
		 92 94 0 93 95 0 94 88 0 95 89 0 96 97 0 98 99 0 100 101 0 102 103 0 96 98 0 97 99 0
		 98 100 0 99 101 0 100 102 0 101 103 0 102 96 0 103 97 0;
	setAttr -s 78 -ch 312 ".fc[0:77]" -type "polyFaces" 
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
		mu 0 4 188 189 190 191
		f 4 96 101 -98 -101
		mu 0 4 192 193 194 195
		f 4 97 103 -99 -103
		mu 0 4 196 197 198 199
		f 4 98 105 -100 -105
		mu 0 4 200 201 202 203
		f 4 99 107 -97 -107
		mu 0 4 204 205 206 207
		f 4 -108 -106 -104 -102
		mu 0 4 208 209 210 211
		f 4 106 100 102 104
		mu 0 4 212 213 214 215
		f 4 108 113 -110 -113
		mu 0 4 216 217 218 219
		f 4 109 115 -111 -115
		mu 0 4 220 221 222 223
		f 4 110 117 -112 -117
		mu 0 4 224 225 226 227
		f 4 111 119 -109 -119
		mu 0 4 228 229 230 231
		f 4 -120 -118 -116 -114
		mu 0 4 232 233 234 235
		f 4 118 112 114 116
		mu 0 4 236 237 238 239
		f 4 120 125 -122 -125
		mu 0 4 240 241 242 243
		f 4 121 127 -123 -127
		mu 0 4 244 245 246 247
		f 4 122 129 -124 -129
		mu 0 4 248 249 250 251
		f 4 123 131 -121 -131
		mu 0 4 252 253 254 255
		f 4 -132 -130 -128 -126
		mu 0 4 256 257 258 259
		f 4 130 124 126 128
		mu 0 4 260 261 262 263
		f 4 132 137 -134 -137
		mu 0 4 264 265 266 267
		f 4 133 139 -135 -139
		mu 0 4 268 269 270 271
		f 4 134 141 -136 -141
		mu 0 4 272 273 274 275
		f 4 135 143 -133 -143
		mu 0 4 276 277 278 279
		f 4 -144 -142 -140 -138
		mu 0 4 280 281 282 283
		f 4 142 136 138 140
		mu 0 4 284 285 286 287
		f 4 144 149 -146 -149
		mu 0 4 288 289 290 291
		f 4 145 151 -147 -151
		mu 0 4 292 293 294 295
		f 4 146 153 -148 -153
		mu 0 4 296 297 298 299
		f 4 147 155 -145 -155
		mu 0 4 300 301 302 303
		f 4 -156 -154 -152 -150
		mu 0 4 304 305 306 307
		f 4 154 148 150 152
		mu 0 4 308 309 310 311;
	setAttr ".cd" -type "dataPolyComponent" Index_Data Edge 0 ;
	setAttr ".cvd" -type "dataPolyComponent" Index_Data Vertex 0 ;
	setAttr ".pd[0]" -type "dataPolyComponent" Index_Data UV 0 ;
	setAttr ".hfd" -type "dataPolyComponent" Index_Data Face 0 ;
	setAttr ".ndt" 0;
createNode lightLinker -s -n "lightLinker1";
	rename -uid "FC682FE1-4A57-F708-353E-2195F22C5AAF";
	setAttr -s 6 ".lnk";
	setAttr -s 6 ".slnk";
createNode displayLayerManager -n "layerManager";
	rename -uid "3D28BBC8-4129-949B-0E8A-8285961C8AE5";
createNode displayLayer -n "defaultLayer";
	rename -uid "4081F01D-4FD2-004B-D1CB-5AB783C8DDCE";
	setAttr ".ufem" -type "stringArray" 0  ;
createNode renderLayerManager -n "renderLayerManager";
	rename -uid "C16294E3-4596-37F1-2B49-218278E23138";
createNode renderLayer -n "defaultRenderLayer";
	rename -uid "396DB155-4BE1-808F-4FFA-2881C5EDF8F7";
	setAttr ".g" yes;
createNode lambert -n "M_BenchPaint";
	rename -uid "14DC48A8-46D0-B5CF-D0F1-B5B7D916E532";
	setAttr ".c" -type "float3" 1 1 1 ;
createNode shadingEngine -n "M_BenchPaintSG";
	rename -uid "CF8C339B-4C86-2FFE-580A-B6A0AF5BD5DC";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo1";
	rename -uid "5422D698-4737-5EC8-DF48-6D820A29B6F3";
createNode lambert -n "M_WindowWarm";
	rename -uid "CD26FB33-4B67-200A-162F-B1908DA03C85";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_WindowWarmSG";
	rename -uid "FB0BE854-4CF1-C92E-B780-089FA1F390F2";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo2";
	rename -uid "A1619CCC-41A9-4BFB-C469-D6A2C1187771";
createNode lambert -n "M_NeonRose";
	rename -uid "1CBA0CCE-4FD5-AAC6-EFEB-119F364C91EB";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_NeonRoseSG";
	rename -uid "F5D022CD-4449-9B2D-CD2C-B99A19109F49";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo3";
	rename -uid "2AAE8DCC-4B72-AED7-FE7F-26B89F75F68A";
createNode lambert -n "M_NeonTeal";
	rename -uid "70029789-400D-8CC5-0B20-B79189345BEF";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_NeonTealSG";
	rename -uid "B77E5B00-4977-C19C-E309-EB9C78A70F71";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo4";
	rename -uid "B4CE9F51-46ED-92EC-1F96-BDA50EAA27E6";
createNode groupId -n "groupId1";
	rename -uid "61C95B03-454B-26B9-3115-0486E31F160D";
	setAttr ".ihi" 0;
createNode script -n "uiConfigurationScriptNode";
	rename -uid "577D096A-4E9C-8DF6-1342-9383C3FB88AC";
	setAttr ".b" -type "string" "// Maya Mel UI Configuration File.\n// No UI generated in batch mode.\n";
	setAttr ".st" 3;
createNode script -n "sceneConfigurationScriptNode";
	rename -uid "95174BEE-4B00-40F6-3977-19AE7D66F90F";
	setAttr ".b" -type "string" "playbackOptions -min 1 -max 120 -ast 1 -aet 200 ";
	setAttr ".st" 6;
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
	setAttr -s 6 ".st";
select -ne :renderGlobalsList1;
select -ne :defaultShaderList1;
	setAttr -s 10 ".s";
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
connectAttr "groupId1.id" "BenchShape.iog.og[0].gid";
connectAttr "M_BenchPaintSG.mwc" "BenchShape.iog.og[0].gco";
relationship "link" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_BenchPaintSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_NeonRoseSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_NeonTealSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_BenchPaintSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_NeonRoseSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_NeonTealSG.message" ":defaultLightSet.message";
connectAttr "layerManager.dli[0]" "defaultLayer.id";
connectAttr "renderLayerManager.rlmi[0]" "defaultRenderLayer.rlid";
connectAttr "M_BenchPaint.oc" "M_BenchPaintSG.ss";
connectAttr "BenchShape.iog.og[0]" "M_BenchPaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_BenchPaintSG.gn" -na;
connectAttr "M_BenchPaintSG.msg" "materialInfo1.sg";
connectAttr "M_WindowWarm.oc" "M_WindowWarmSG.ss";
connectAttr "M_WindowWarmSG.msg" "materialInfo2.sg";
connectAttr "M_NeonRose.oc" "M_NeonRoseSG.ss";
connectAttr "M_NeonRoseSG.msg" "materialInfo3.sg";
connectAttr "M_NeonTeal.oc" "M_NeonTealSG.ss";
connectAttr "M_NeonTealSG.msg" "materialInfo4.sg";
connectAttr "M_BenchPaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_WindowWarmSG.pa" ":renderPartition.st" -na;
connectAttr "M_NeonRoseSG.pa" ":renderPartition.st" -na;
connectAttr "M_NeonTealSG.pa" ":renderPartition.st" -na;
connectAttr "M_BenchPaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_WindowWarm.msg" ":defaultShaderList1.s" -na;
connectAttr "M_NeonRose.msg" ":defaultShaderList1.s" -na;
connectAttr "M_NeonTeal.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of Bench.ma
