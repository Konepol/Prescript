//Maya ASCII 2026 scene
//Name: VendingMachine.ma
//Last modified: Sat, Dec 19, 2026 03:52:32 AM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "7FBCCE0A-4EC0-2AE6-FF48-03A051C7C1E6";
createNode transform -s -n "persp";
	rename -uid "139DD4E8-4299-B602-4D1B-018E25E04027";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 28 21 28 ;
	setAttr ".r" -type "double3" -27.938352729602379 44.999999999999972 -5.172681101354183e-14 ;
createNode camera -s -n "perspShape" -p "persp";
	rename -uid "594F49BA-40FA-606C-4DC3-EB9088028969";
	setAttr -k off ".v" no;
	setAttr ".fl" 34.999999999999993;
	setAttr ".coi" 44.82186966202994;
	setAttr ".imn" -type "string" "persp";
	setAttr ".den" -type "string" "persp_depth";
	setAttr ".man" -type "string" "persp_mask";
	setAttr ".hc" -type "string" "viewSet -p %camera";
createNode transform -s -n "top";
	rename -uid "3649E4B6-4AD8-B9A1-9802-698DDCB99D2C";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 1000.1 0 ;
	setAttr ".r" -type "double3" -90 0 0 ;
createNode camera -s -n "topShape" -p "top";
	rename -uid "C5136271-40AF-9774-5C75-669E43917B5F";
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
	rename -uid "798C5BB1-4DCE-2785-4DF9-8787CE679D2E";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 0 1000.1 ;
createNode camera -s -n "frontShape" -p "front";
	rename -uid "2F5F7CA1-4E98-DC13-E172-68BC2C9465D5";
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
	rename -uid "482438A9-4805-5A61-AB9D-78B2634C8E92";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 1000.1 0 0 ;
	setAttr ".r" -type "double3" 0 90 0 ;
createNode camera -s -n "sideShape" -p "side";
	rename -uid "811FF656-49CF-37A9-B5B7-908B0B6E900B";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "side";
	setAttr ".den" -type "string" "side_depth";
	setAttr ".man" -type "string" "side_mask";
	setAttr ".hc" -type "string" "viewSet -s %camera";
	setAttr ".o" yes;
createNode transform -n "VendingMachine";
	rename -uid "ADD262A3-48C5-6DA7-C562-8B89EC4934C0";
createNode mesh -n "VendingMachineShape" -p "VendingMachine";
	rename -uid "FB64DCB7-4ED2-5145-94D0-A5853FD1FAAE";
	setAttr -k off ".v";
	setAttr -s 2 ".iog[0].og";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 2 "f[0:5]" "f[12:107]";
	setAttr ".iog[0].og[1].gcl" -type "componentList" 1 "f[6:11]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 18 "f[2]" "f[8]" "f[14]" "f[20]" "f[26]" "f[32]" "f[38]" "f[44]" "f[50]" "f[56]" "f[62]" "f[68]" "f[74]" "f[80]" "f[86]" "f[92]" "f[98]" "f[104]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 18 "f[3]" "f[9]" "f[15]" "f[21]" "f[27]" "f[33]" "f[39]" "f[45]" "f[51]" "f[57]" "f[63]" "f[69]" "f[75]" "f[81]" "f[87]" "f[93]" "f[99]" "f[105]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 18 "f[0]" "f[6]" "f[12]" "f[18]" "f[24]" "f[30]" "f[36]" "f[42]" "f[48]" "f[54]" "f[60]" "f[66]" "f[72]" "f[78]" "f[84]" "f[90]" "f[96]" "f[102]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 18 "f[5]" "f[11]" "f[17]" "f[23]" "f[29]" "f[35]" "f[41]" "f[47]" "f[53]" "f[59]" "f[65]" "f[71]" "f[77]" "f[83]" "f[89]" "f[95]" "f[101]" "f[107]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 18 "f[4]" "f[10]" "f[16]" "f[22]" "f[28]" "f[34]" "f[40]" "f[46]" "f[52]" "f[58]" "f[64]" "f[70]" "f[76]" "f[82]" "f[88]" "f[94]" "f[100]" "f[106]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 18 "f[1]" "f[7]" "f[13]" "f[19]" "f[25]" "f[31]" "f[37]" "f[43]" "f[49]" "f[55]" "f[61]" "f[67]" "f[73]" "f[79]" "f[85]" "f[91]" "f[97]" "f[103]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 422 ".uvst[0].uvsp";
	setAttr ".uvst[0].uvsp[0:249]" -type "float2" 0.057617188 0.89355469 0.10644531
		 0.89355469 0.10644531 0.94238281 0.057617188 0.94238281 0.051757813 0.94238281 0.0029296875
		 0.94238281 0.0029296875 0.89355469 0.051757813 0.89355469 0.10644531 0.94238281 0.057617188
		 0.94238281 0.057617188 0.89355469 0.10644531 0.89355469 0.16113281 0.94238281 0.11230469
		 0.94238281 0.11230469 0.89355469 0.16113281 0.89355469 0.057617188 0.89355469 0.10644531
		 0.89355469 0.10644531 0.94238281 0.057617188 0.94238281 0.057617188 0.89355469 0.10644531
		 0.89355469 0.10644531 0.94238281 0.057617188 0.94238281 0.33000001 0 0.66333336 0
		 0.66333336 0.25 0.33000001 0.25 0.66333336 0.5 0.33000001 0.5 0.66333336 0.75 0.33000001
		 0.75 0.66333336 1 0.33000001 1 1 0 1 0.25 0 0 0 0.25 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469
		 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219
		 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969
		 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469
		 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219
		 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969
		 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469
		 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219
		 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969
		 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469
		 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219
		 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969
		 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469
		 0.99707031 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219
		 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969
		 0.99707031 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031
		 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469
		 0.94238281 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219
		 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969
		 0.94238281 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469
		 0.94238281 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219
		 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969
		 0.94238281 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469
		 0.94238281 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219
		 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969
		 0.94238281 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469
		 0.94238281 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219
		 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969
		 0.94238281 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031
		 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281;
	setAttr ".uvst[0].uvsp[250:421]" 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469 0.94238281
		 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281
		 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969 0.94238281
		 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469 0.94238281
		 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281
		 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969 0.94238281
		 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.71386719 0.89355469 0.76269531 0.89355469
		 0.76269531 0.94238281 0.71386719 0.94238281 0.70800781 0.94238281 0.65917969 0.94238281
		 0.65917969 0.89355469 0.70800781 0.89355469 0.76269531 0.94238281 0.71386719 0.94238281
		 0.71386719 0.89355469 0.76269531 0.89355469 0.81738281 0.94238281 0.76855469 0.94238281
		 0.76855469 0.89355469 0.81738281 0.89355469 0.71386719 0.89355469 0.76269531 0.89355469
		 0.76269531 0.94238281 0.71386719 0.94238281 0.71386719 0.89355469 0.76269531 0.89355469
		 0.76269531 0.94238281 0.71386719 0.94238281 0.38574219 0.94824219 0.43457031 0.94824219
		 0.43457031 0.99707031 0.38574219 0.99707031 0.37988281 0.99707031 0.33105469 0.99707031
		 0.33105469 0.94824219 0.37988281 0.94824219 0.43457031 0.99707031 0.38574219 0.99707031
		 0.38574219 0.94824219 0.43457031 0.94824219 0.48925781 0.99707031 0.44042969 0.99707031
		 0.44042969 0.94824219 0.48925781 0.94824219 0.38574219 0.94824219 0.43457031 0.94824219
		 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.94824219 0.43457031 0.94824219
		 0.43457031 0.99707031 0.38574219 0.99707031 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.37988281 0.94238281 0.33105469 0.94238281
		 0.33105469 0.89355469 0.37988281 0.89355469 0.43457031 0.94238281 0.38574219 0.94238281
		 0.38574219 0.89355469 0.43457031 0.89355469 0.48925781 0.94238281 0.44042969 0.94238281
		 0.44042969 0.89355469 0.48925781 0.89355469 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.38574219 0.89355469 0.43457031 0.89355469
		 0.43457031 0.94238281 0.38574219 0.94238281 0.22167969 0.94824219 0.27050781 0.94824219
		 0.27050781 0.99707031 0.22167969 0.99707031 0.21582031 0.99707031 0.16699219 0.99707031
		 0.16699219 0.94824219 0.21582031 0.94824219 0.27050781 0.99707031 0.22167969 0.99707031
		 0.22167969 0.94824219 0.27050781 0.94824219 0.32519531 0.99707031 0.27636719 0.99707031
		 0.27636719 0.94824219 0.32519531 0.94824219 0.22167969 0.94824219 0.27050781 0.94824219
		 0.27050781 0.99707031 0.22167969 0.99707031 0.22167969 0.94824219 0.27050781 0.94824219
		 0.27050781 0.99707031 0.22167969 0.99707031 0.057617188 0.84596348 0.096195281 0.83886719
		 0.10644531 0.88059902 0.067867219 0.88769531 0.051757813 0.88769531 0.0029296875
		 0.88769531 0.0029296875 0.83886719 0.051757813 0.83886719 0.096195281 0.88769531
		 0.057617188 0.88059902 0.067867219 0.83886719 0.10644531 0.84596348 0.16113281 0.88769531
		 0.11230469 0.88769531 0.11230469 0.83886719 0.16113281 0.83886719 0.057617188 0.83886719
		 0.10644531 0.83886719 0.10644531 0.88769531 0.057617188 0.88769531 0.057617188 0.83886719
		 0.10644531 0.83886719 0.10644531 0.88769531 0.057617188 0.88769531;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 144 ".vt[0:143]"  -47.5 0 37.5 47.5 0 37.5 -47.5 190 37.5 47.5 190 37.5
		 -47.5 190 -37.5 47.5 190 -37.5 -47.5 0 -37.5 47.5 0 -37.5 -20 77.5 -37 40 77.5 -37
		 -20 172.5 -37 40 172.5 -37 -20 172.5 -39 40 172.5 -39 -20 77.5 -39 40 77.5 -39 -20 83.5 -38
		 40 83.5 -38 -20 86.5 -38 40 86.5 -38 -20 86.5 -40 40 86.5 -40 -20 83.5 -40 40 83.5 -40
		 -20 108.5 -38 40 108.5 -38 -20 111.5 -38 40 111.5 -38 -20 111.5 -40 40 111.5 -40
		 -20 108.5 -40 40 108.5 -40 -20 133.5 -38 40 133.5 -38 -20 136.5 -38 40 136.5 -38
		 -20 136.5 -40 40 136.5 -40 -20 133.5 -40 40 133.5 -40 -20 158.5 -38 40 158.5 -38
		 -20 161.5 -38 40 161.5 -38 -20 161.5 -40 40 161.5 -40 -20 158.5 -40 40 158.5 -40
		 -41 90 -37 -25 90 -37 -41 160 -37 -25 160 -37 -41 160 -40 -25 160 -40 -41 90 -40
		 -25 90 -40 -37 95.5 -39 -29 95.5 -39 -37 100.5 -39 -29 100.5 -39 -37 100.5 -41 -29 100.5 -41
		 -37 95.5 -41 -29 95.5 -41 -37 105.5 -39 -29 105.5 -39 -37 110.5 -39 -29 110.5 -39
		 -37 110.5 -41 -29 110.5 -41 -37 105.5 -41 -29 105.5 -41 -37 115.5 -39 -29 115.5 -39
		 -37 120.5 -39 -29 120.5 -39 -37 120.5 -41 -29 120.5 -41 -37 115.5 -41 -29 115.5 -41
		 -37 125.5 -39 -29 125.5 -39 -37 130.5 -39 -29 130.5 -39 -37 130.5 -41 -29 130.5 -41
		 -37 125.5 -41 -29 125.5 -41 -37 135.5 -39 -29 135.5 -39 -37 140.5 -39 -29 140.5 -39
		 -37 140.5 -41 -29 140.5 -41 -37 135.5 -41 -29 135.5 -41 -37 145.5 -39 -29 145.5 -39
		 -37 150.5 -39 -29 150.5 -39 -37 150.5 -41 -29 150.5 -41 -37 145.5 -41 -29 145.5 -41
		 -30 33 -36.5 30 33 -36.5 -30 51 -36.5 30 51 -36.5 -30 51 -39.5 30 51 -39.5 -30 33 -39.5
		 30 33 -39.5 -50 189 40 50 189 40 -50 197 40 50 197 40 -50 197 -40 50 197 -40 -50 189 -40
		 50 189 -40 -35 174 -37.59999847 35 174 -37.59999847 -35 186 -37.59999847 35 186 -37.59999847
		 -35 186 -38.59999847 35 186 -38.59999847 -35 174 -38.59999847 35 174 -38.59999847
		 -52.5 0 42.5 52.5 0 42.5 -52.5 8 42.5 52.5 8 42.5 -52.5 8 -42.5 52.5 8 -42.5 -52.5 0 -42.5
		 52.5 0 -42.5 25.095703125 51.88181686 -37.5 40.74606323 48.55522919 -37.5 29.25393677 71.44477081 -37.5
		 44.90429688 68.11817932 -37.5 29.25393677 71.44477081 -38.5 44.90429688 68.11817932 -38.5
		 25.095703125 51.88181686 -38.5 40.74606323 48.55522919 -38.5;
	setAttr -s 216 ".ed";
	setAttr ".ed[0:165]"  0 1 0 2 3 0 4 5 0 6 7 0 0 2 0 1 3 0 2 4 0 3 5 0 4 6 0
		 5 7 0 6 0 0 7 1 0 8 9 0 10 11 0 12 13 0 14 15 0 8 10 0 9 11 0 10 12 0 11 13 0 12 14 0
		 13 15 0 14 8 0 15 9 0 16 17 0 18 19 0 20 21 0 22 23 0 16 18 0 17 19 0 18 20 0 19 21 0
		 20 22 0 21 23 0 22 16 0 23 17 0 24 25 0 26 27 0 28 29 0 30 31 0 24 26 0 25 27 0 26 28 0
		 27 29 0 28 30 0 29 31 0 30 24 0 31 25 0 32 33 0 34 35 0 36 37 0 38 39 0 32 34 0 33 35 0
		 34 36 0 35 37 0 36 38 0 37 39 0 38 32 0 39 33 0 40 41 0 42 43 0 44 45 0 46 47 0 40 42 0
		 41 43 0 42 44 0 43 45 0 44 46 0 45 47 0 46 40 0 47 41 0 48 49 0 50 51 0 52 53 0 54 55 0
		 48 50 0 49 51 0 50 52 0 51 53 0 52 54 0 53 55 0 54 48 0 55 49 0 56 57 0 58 59 0 60 61 0
		 62 63 0 56 58 0 57 59 0 58 60 0 59 61 0 60 62 0 61 63 0 62 56 0 63 57 0 64 65 0 66 67 0
		 68 69 0 70 71 0 64 66 0 65 67 0 66 68 0 67 69 0 68 70 0 69 71 0 70 64 0 71 65 0 72 73 0
		 74 75 0 76 77 0 78 79 0 72 74 0 73 75 0 74 76 0 75 77 0 76 78 0 77 79 0 78 72 0 79 73 0
		 80 81 0 82 83 0 84 85 0 86 87 0 80 82 0 81 83 0 82 84 0 83 85 0 84 86 0 85 87 0 86 80 0
		 87 81 0 88 89 0 90 91 0 92 93 0 94 95 0 88 90 0 89 91 0 90 92 0 91 93 0 92 94 0 93 95 0
		 94 88 0 95 89 0 96 97 0 98 99 0 100 101 0 102 103 0 96 98 0 97 99 0 98 100 0 99 101 0
		 100 102 0 101 103 0 102 96 0 103 97 0 104 105 0 106 107 0 108 109 0 110 111 0 104 106 0
		 105 107 0 106 108 0 107 109 0 108 110 0 109 111 0;
	setAttr ".ed[166:215]" 110 104 0 111 105 0 112 113 0 114 115 0 116 117 0 118 119 0
		 112 114 0 113 115 0 114 116 0 115 117 0 116 118 0 117 119 0 118 112 0 119 113 0 120 121 0
		 122 123 0 124 125 0 126 127 0 120 122 0 121 123 0 122 124 0 123 125 0 124 126 0 125 127 0
		 126 120 0 127 121 0 128 129 0 130 131 0 132 133 0 134 135 0 128 130 0 129 131 0 130 132 0
		 131 133 0 132 134 0 133 135 0 134 128 0 135 129 0 136 137 0 138 139 0 140 141 0 142 143 0
		 136 138 0 137 139 0 138 140 0 139 141 0 140 142 0 141 143 0 142 136 0 143 137 0;
	setAttr -s 108 -ch 432 ".fc[0:107]" -type "polyFaces" 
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
		mu 0 4 27 26 28 29
		f 4 14 21 -16 -21
		mu 0 4 29 28 30 31
		f 4 15 23 -13 -23
		mu 0 4 31 30 32 33
		f 4 -24 -22 -20 -18
		mu 0 4 25 34 35 26
		f 4 22 16 18 20
		mu 0 4 36 24 27 37
		f 4 24 29 -26 -29
		mu 0 4 38 39 40 41
		f 4 25 31 -27 -31
		mu 0 4 42 43 44 45
		f 4 26 33 -28 -33
		mu 0 4 46 47 48 49
		f 4 27 35 -25 -35
		mu 0 4 50 51 52 53
		f 4 -36 -34 -32 -30
		mu 0 4 54 55 56 57
		f 4 34 28 30 32
		mu 0 4 58 59 60 61
		f 4 36 41 -38 -41
		mu 0 4 62 63 64 65
		f 4 37 43 -39 -43
		mu 0 4 66 67 68 69
		f 4 38 45 -40 -45
		mu 0 4 70 71 72 73
		f 4 39 47 -37 -47
		mu 0 4 74 75 76 77
		f 4 -48 -46 -44 -42
		mu 0 4 78 79 80 81
		f 4 46 40 42 44
		mu 0 4 82 83 84 85
		f 4 48 53 -50 -53
		mu 0 4 86 87 88 89
		f 4 49 55 -51 -55
		mu 0 4 90 91 92 93
		f 4 50 57 -52 -57
		mu 0 4 94 95 96 97
		f 4 51 59 -49 -59
		mu 0 4 98 99 100 101
		f 4 -60 -58 -56 -54
		mu 0 4 102 103 104 105
		f 4 58 52 54 56
		mu 0 4 106 107 108 109
		f 4 60 65 -62 -65
		mu 0 4 110 111 112 113
		f 4 61 67 -63 -67
		mu 0 4 114 115 116 117
		f 4 62 69 -64 -69
		mu 0 4 118 119 120 121
		f 4 63 71 -61 -71
		mu 0 4 122 123 124 125
		f 4 -72 -70 -68 -66
		mu 0 4 126 127 128 129
		f 4 70 64 66 68
		mu 0 4 130 131 132 133
		f 4 72 77 -74 -77
		mu 0 4 134 135 136 137
		f 4 73 79 -75 -79
		mu 0 4 138 139 140 141
		f 4 74 81 -76 -81
		mu 0 4 142 143 144 145
		f 4 75 83 -73 -83
		mu 0 4 146 147 148 149
		f 4 -84 -82 -80 -78
		mu 0 4 150 151 152 153
		f 4 82 76 78 80
		mu 0 4 154 155 156 157
		f 4 84 89 -86 -89
		mu 0 4 158 159 160 161
		f 4 85 91 -87 -91
		mu 0 4 162 163 164 165
		f 4 86 93 -88 -93
		mu 0 4 166 167 168 169
		f 4 87 95 -85 -95
		mu 0 4 170 171 172 173
		f 4 -96 -94 -92 -90
		mu 0 4 174 175 176 177
		f 4 94 88 90 92
		mu 0 4 178 179 180 181
		f 4 96 101 -98 -101
		mu 0 4 182 183 184 185
		f 4 97 103 -99 -103
		mu 0 4 186 187 188 189
		f 4 98 105 -100 -105
		mu 0 4 190 191 192 193
		f 4 99 107 -97 -107
		mu 0 4 194 195 196 197
		f 4 -108 -106 -104 -102
		mu 0 4 198 199 200 201
		f 4 106 100 102 104
		mu 0 4 202 203 204 205
		f 4 108 113 -110 -113
		mu 0 4 206 207 208 209
		f 4 109 115 -111 -115
		mu 0 4 210 211 212 213
		f 4 110 117 -112 -117
		mu 0 4 214 215 216 217
		f 4 111 119 -109 -119
		mu 0 4 218 219 220 221
		f 4 -120 -118 -116 -114
		mu 0 4 222 223 224 225
		f 4 118 112 114 116
		mu 0 4 226 227 228 229
		f 4 120 125 -122 -125
		mu 0 4 230 231 232 233
		f 4 121 127 -123 -127
		mu 0 4 234 235 236 237
		f 4 122 129 -124 -129
		mu 0 4 238 239 240 241
		f 4 123 131 -121 -131
		mu 0 4 242 243 244 245
		f 4 -132 -130 -128 -126
		mu 0 4 246 247 248 249
		f 4 130 124 126 128
		mu 0 4 250 251 252 253
		f 4 132 137 -134 -137
		mu 0 4 254 255 256 257
		f 4 133 139 -135 -139
		mu 0 4 258 259 260 261
		f 4 134 141 -136 -141
		mu 0 4 262 263 264 265
		f 4 135 143 -133 -143
		mu 0 4 266 267 268 269
		f 4 -144 -142 -140 -138
		mu 0 4 270 271 272 273
		f 4 142 136 138 140
		mu 0 4 274 275 276 277
		f 4 144 149 -146 -149
		mu 0 4 278 279 280 281
		f 4 145 151 -147 -151
		mu 0 4 282 283 284 285
		f 4 146 153 -148 -153
		mu 0 4 286 287 288 289
		f 4 147 155 -145 -155
		mu 0 4 290 291 292 293
		f 4 -156 -154 -152 -150
		mu 0 4 294 295 296 297
		f 4 154 148 150 152
		mu 0 4 298 299 300 301
		f 4 156 161 -158 -161
		mu 0 4 302 303 304 305
		f 4 157 163 -159 -163
		mu 0 4 306 307 308 309
		f 4 158 165 -160 -165
		mu 0 4 310 311 312 313
		f 4 159 167 -157 -167
		mu 0 4 314 315 316 317
		f 4 -168 -166 -164 -162
		mu 0 4 318 319 320 321
		f 4 166 160 162 164
		mu 0 4 322 323 324 325
		f 4 168 173 -170 -173
		mu 0 4 326 327 328 329
		f 4 169 175 -171 -175
		mu 0 4 330 331 332 333
		f 4 170 177 -172 -177
		mu 0 4 334 335 336 337
		f 4 171 179 -169 -179
		mu 0 4 338 339 340 341
		f 4 -180 -178 -176 -174
		mu 0 4 342 343 344 345
		f 4 178 172 174 176
		mu 0 4 346 347 348 349
		f 4 180 185 -182 -185
		mu 0 4 350 351 352 353
		f 4 181 187 -183 -187
		mu 0 4 354 355 356 357
		f 4 182 189 -184 -189
		mu 0 4 358 359 360 361
		f 4 183 191 -181 -191
		mu 0 4 362 363 364 365
		f 4 -192 -190 -188 -186
		mu 0 4 366 367 368 369
		f 4 190 184 186 188
		mu 0 4 370 371 372 373
		f 4 192 197 -194 -197
		mu 0 4 374 375 376 377
		f 4 193 199 -195 -199
		mu 0 4 378 379 380 381
		f 4 194 201 -196 -201
		mu 0 4 382 383 384 385
		f 4 195 203 -193 -203
		mu 0 4 386 387 388 389
		f 4 -204 -202 -200 -198
		mu 0 4 390 391 392 393
		f 4 202 196 198 200
		mu 0 4 394 395 396 397
		f 4 204 209 -206 -209
		mu 0 4 398 399 400 401
		f 4 205 211 -207 -211
		mu 0 4 402 403 404 405
		f 4 206 213 -208 -213
		mu 0 4 406 407 408 409
		f 4 207 215 -205 -215
		mu 0 4 410 411 412 413
		f 4 -216 -214 -212 -210
		mu 0 4 414 415 416 417
		f 4 214 208 210 212
		mu 0 4 418 419 420 421;
	setAttr ".cd" -type "dataPolyComponent" Index_Data Edge 0 ;
	setAttr ".cvd" -type "dataPolyComponent" Index_Data Vertex 0 ;
	setAttr ".pd[0]" -type "dataPolyComponent" Index_Data UV 0 ;
	setAttr ".hfd" -type "dataPolyComponent" Index_Data Face 0 ;
	setAttr ".ndt" 0;
createNode lightLinker -s -n "lightLinker1";
	rename -uid "B70B6461-46C1-707D-A550-FF9F60B14CAA";
	setAttr -s 6 ".lnk";
	setAttr -s 6 ".slnk";
createNode displayLayerManager -n "layerManager";
	rename -uid "4D9369B8-4A7A-2495-C072-E399CC3D58DD";
createNode displayLayer -n "defaultLayer";
	rename -uid "143211ED-47AB-37AA-360D-A0B5D6C0130B";
	setAttr ".ufem" -type "stringArray" 0  ;
createNode renderLayerManager -n "renderLayerManager";
	rename -uid "7750A04D-4D6A-2ECB-78C4-97857C62720E";
createNode renderLayer -n "defaultRenderLayer";
	rename -uid "FAA965F1-4D68-8A71-B23C-7E8419695053";
	setAttr ".g" yes;
createNode lambert -n "M_VendingMachinePaint";
	rename -uid "6A4F428F-4EE5-65C6-210C-25BA52860889";
	setAttr ".c" -type "float3" 1 1 1 ;
createNode shadingEngine -n "M_VendingMachinePaintSG";
	rename -uid "587F7AA4-4E7E-240B-6DC7-DFB3595239FD";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo1";
	rename -uid "2B93C5A4-490F-2711-47DE-388B0EC7851F";
createNode lambert -n "M_WindowWarm";
	rename -uid "35B36825-48F0-5010-663E-78BF651F1464";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_WindowWarmSG";
	rename -uid "A86A206E-49F2-A93C-456D-EEBC523B6ADE";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo2";
	rename -uid "BC2ECD88-433F-1106-F91E-74883884079A";
createNode lambert -n "M_NeonRose";
	rename -uid "068C8A61-4497-1F07-A813-038D07689AB8";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_NeonRoseSG";
	rename -uid "BECFFE49-429A-DB91-2250-CFA1A7060880";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo3";
	rename -uid "5D389844-428F-DF0D-A9BF-5883D046304F";
createNode lambert -n "M_NeonTeal";
	rename -uid "B33FFACE-47E6-C2F4-A98A-71BC59BAE852";
	setAttr ".c" -type "float3" 0.1 0.1 0.12 ;
createNode shadingEngine -n "M_NeonTealSG";
	rename -uid "D5D0C078-4DA7-39C8-F34A-66A38F479380";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo4";
	rename -uid "1A6FA78F-4412-5115-2C9D-39B9645D0893";
createNode groupId -n "groupId1";
	rename -uid "4382997E-4DA9-3453-D8A1-B7B19AB9A669";
	setAttr ".ihi" 0;
createNode groupId -n "groupId2";
	rename -uid "840D68E6-48BE-2AE5-4890-AEBEA7940E7D";
	setAttr ".ihi" 0;
createNode script -n "uiConfigurationScriptNode";
	rename -uid "C0B80F8C-49C8-1360-7D7E-A0A0BD96F94E";
	setAttr ".b" -type "string" "// Maya Mel UI Configuration File.\n// No UI generated in batch mode.\n";
	setAttr ".st" 3;
createNode script -n "sceneConfigurationScriptNode";
	rename -uid "B247A620-4D4E-7EAA-4267-DE92E06DEF1C";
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
connectAttr "groupId1.id" "VendingMachineShape.iog.og[0].gid";
connectAttr "M_VendingMachinePaintSG.mwc" "VendingMachineShape.iog.og[0].gco";
connectAttr "groupId2.id" "VendingMachineShape.iog.og[1].gid";
connectAttr "M_WindowWarmSG.mwc" "VendingMachineShape.iog.og[1].gco";
relationship "link" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_VendingMachinePaintSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_NeonRoseSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_NeonTealSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_VendingMachinePaintSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_WindowWarmSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_NeonRoseSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_NeonTealSG.message" ":defaultLightSet.message";
connectAttr "layerManager.dli[0]" "defaultLayer.id";
connectAttr "renderLayerManager.rlmi[0]" "defaultRenderLayer.rlid";
connectAttr "M_VendingMachinePaint.oc" "M_VendingMachinePaintSG.ss";
connectAttr "VendingMachineShape.iog.og[0]" "M_VendingMachinePaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_VendingMachinePaintSG.gn" -na;
connectAttr "M_VendingMachinePaintSG.msg" "materialInfo1.sg";
connectAttr "M_WindowWarm.oc" "M_WindowWarmSG.ss";
connectAttr "VendingMachineShape.iog.og[1]" "M_WindowWarmSG.dsm" -na;
connectAttr "groupId2.msg" "M_WindowWarmSG.gn" -na;
connectAttr "M_WindowWarmSG.msg" "materialInfo2.sg";
connectAttr "M_NeonRose.oc" "M_NeonRoseSG.ss";
connectAttr "M_NeonRoseSG.msg" "materialInfo3.sg";
connectAttr "M_NeonTeal.oc" "M_NeonTealSG.ss";
connectAttr "M_NeonTealSG.msg" "materialInfo4.sg";
connectAttr "M_VendingMachinePaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_WindowWarmSG.pa" ":renderPartition.st" -na;
connectAttr "M_NeonRoseSG.pa" ":renderPartition.st" -na;
connectAttr "M_NeonTealSG.pa" ":renderPartition.st" -na;
connectAttr "M_VendingMachinePaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_WindowWarm.msg" ":defaultShaderList1.s" -na;
connectAttr "M_NeonRose.msg" ":defaultShaderList1.s" -na;
connectAttr "M_NeonTeal.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of VendingMachine.ma
