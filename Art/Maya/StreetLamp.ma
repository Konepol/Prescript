//Maya ASCII 2026 scene
//Name: StreetLamp.ma
//Last modified: Fri, Dec 18, 2026 08:10:31 PM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "88BE5443-4947-62FF-CF78-0EA439E93760";
createNode transform -s -n "persp";
	rename -uid "A59B5BA5-497B-AC16-A137-60BE8A5F7540";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 28 21 28 ;
	setAttr ".r" -type "double3" -27.938352729602379 44.999999999999972 -5.172681101354183e-14 ;
createNode camera -s -n "perspShape" -p "persp";
	rename -uid "0AE167D9-41A9-CEF9-041B-DC8D948E29F5";
	setAttr -k off ".v" no;
	setAttr ".fl" 34.999999999999993;
	setAttr ".coi" 44.82186966202994;
	setAttr ".imn" -type "string" "persp";
	setAttr ".den" -type "string" "persp_depth";
	setAttr ".man" -type "string" "persp_mask";
	setAttr ".hc" -type "string" "viewSet -p %camera";
createNode transform -s -n "top";
	rename -uid "FCAE2F09-4B83-B5EE-C1A7-9A9CD03B7F6F";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 1000.1 0 ;
	setAttr ".r" -type "double3" -90 0 0 ;
createNode camera -s -n "topShape" -p "top";
	rename -uid "48A310FE-4027-7295-BDC6-A0BB2653053F";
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
	rename -uid "2A23A27D-45CE-7FCF-5175-EEB2BEC8A860";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 0 0 1000.1 ;
createNode camera -s -n "frontShape" -p "front";
	rename -uid "4202046F-4BBC-3E42-0EB7-ACBA7A45ABFE";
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
	rename -uid "79425696-4732-2DF2-A11B-C5AD6725F081";
	setAttr ".v" no;
	setAttr ".t" -type "double3" 1000.1 0 0 ;
	setAttr ".r" -type "double3" 0 90 0 ;
createNode camera -s -n "sideShape" -p "side";
	rename -uid "080F8B6C-474B-A215-22B2-E787F0D449F1";
	setAttr -k off ".v" no;
	setAttr ".rnd" no;
	setAttr ".coi" 1000.1;
	setAttr ".ow" 30;
	setAttr ".imn" -type "string" "side";
	setAttr ".den" -type "string" "side_depth";
	setAttr ".man" -type "string" "side_mask";
	setAttr ".hc" -type "string" "viewSet -s %camera";
	setAttr ".o" yes;
createNode transform -n "StreetLamp";
	rename -uid "525A70AA-4E9D-010D-DD2A-19BCE86D1709";
createNode mesh -n "StreetLampShape" -p "StreetLamp";
	rename -uid "48E73C8B-4074-2D3A-F101-58B3A8A48DE2";
	setAttr -k off ".v";
	setAttr -s 2 ".iog[0].og";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 2 "f[0:29]" "f[78:101]";
	setAttr ".iog[0].og[1].gcl" -type "componentList" 1 "f[30:77]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 5 "f[18]" "f[80]" "f[86]" "f[92]" "f[98]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 5 "f[19]" "f[81]" "f[87]" "f[93]" "f[99]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 5 "f[16]" "f[78]" "f[84]" "f[90]" "f[96]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 5 "f[21]" "f[83]" "f[89]" "f[95]" "f[101]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 5 "f[20]" "f[82]" "f[88]" "f[94]" "f[100]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 5 "f[17]" "f[79]" "f[85]" "f[91]" "f[97]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 289 ".uvst[0].uvsp";
	setAttr ".uvst[0].uvsp[0:249]" -type "float2" 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.13085938 0.88085938 0.24414063
		 0.88085938 0.22998047 0.99414063 0.14501953 0.99414063 0.28417969 0.88085938 0.34082031
		 0.88085938 0.36914063 0.9375 0.34082031 0.99414063 0.28417969 0.99414063 0.25585938
		 0.9375 0.090820313 0.99414063 0.034179688 0.99414063 0.005859375 0.9375 0.034179688
		 0.88085938 0.090820313 0.88085938 0.11914063 0.9375 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.50585938 0.88085938 0.61914063
		 0.88085938 0.60700333 0.99414063 0.51799667 0.99414063 0.65917969 0.88085938 0.71582031
		 0.88085938 0.74414063 0.9375 0.71582031 0.99414063 0.65917969 0.99414063 0.63085938
		 0.9375 0.46582031 0.99414063 0.40917969 0.99414063 0.38085938 0.9375 0.40917969 0.88085938
		 0.46582031 0.88085938 0.49414063 0.9375 0.50585938 0.88085938 0.61914063 0.88085938
		 0.61914063 0.99414063 0.50585938 0.99414063 0.49414063 0.99414063 0.38085938 0.99414063
		 0.38085938 0.88085938 0.49414063 0.88085938 0.61914063 0.99414063 0.50585938 0.99414063
		 0.50585938 0.88085938 0.61914063 0.88085938 0.74414063 0.99414063 0.63085938 0.99414063
		 0.63085938 0.88085938 0.74414063 0.88085938 0.50585938 0.96194899 0.61775947 0.88085938
		 0.61914063 0.91305101 0.50724053 0.99414063 0.50724053 0.88085938 0.61914063 0.96194899
		 0.61775947 0.99414063 0.50585938 0.91305101 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.13085938 0.88085938 0.24414063 0.88085938
		 0.20710637 0.99414063 0.16789363 0.99414063 0.28417969 0.88085938 0.34082031 0.88085938
		 0.36914063 0.9375 0.34082031 0.99414063 0.28417969 0.99414063 0.25585938 0.9375 0.090820313
		 0.99414063 0.034179688 0.99414063 0.005859375 0.9375 0.034179688 0.88085938 0.090820313
		 0.88085938 0.11914063 0.9375 0 0.16666667 0.125 0.16666667 0.125 0.33333334 0 0.33333334
		 0.25 0.16666667 0.25 0.33333334 0.375 0.16666667 0.375 0.33333334 0.5 0.16666667
		 0.5 0.33333334 0.625 0.16666667 0.625 0.33333334 0.75 0.16666667 0.75 0.33333334
		 0.875 0.16666667 0.875 0.33333334 1 0.16666667 1 0.33333334 0.125 0.5 0 0.5 0.25
		 0.5 0.375 0.5 0.5 0.5 0.625 0.5 0.75 0.5 0.875 0.5 1 0.5 0.125 0.66666669 0 0.66666669
		 0.25 0.66666669 0.375 0.66666669 0.5 0.66666669 0.625 0.66666669 0.75 0.66666669
		 0.875 0.66666669 1 0.66666669 0.125 0.83333337 0 0.83333337 0.25 0.83333337 0.375
		 0.83333337 0.5 0.83333337 0.625 0.83333337 0.75 0.83333337 0.875 0.83333337 1 0.83333337
		 0.0625 0 0.1875 0 0.3125 0 0.4375 0 0.5625 0 0.6875 0 0.8125 0 0.9375 0 0.0625 1
		 0.1875 1 0.3125 1 0.4375 1 0.5625 1 0.6875 1 0.8125 1 0.9375 1 0.50585938 0.88085938
		 0.61914063 0.88085938 0.61914063 0.99414063 0.50585938 0.99414063 0.49414063 0.99414063
		 0.38085938 0.99414063 0.38085938 0.88085938 0.49414063 0.88085938 0.61914063 0.99414063
		 0.50585938 0.99414063 0.50585938 0.88085938 0.61914063 0.88085938 0.74414063 0.99414063
		 0.63085938 0.99414063 0.63085938 0.88085938 0.74414063 0.88085938 0.50585938 0.88085938
		 0.61914063 0.88085938 0.61914063 0.99414063 0.50585938 0.99414063 0.50585938 0.88085938
		 0.61914063 0.88085938 0.61914063 0.99414063 0.50585938 0.99414063 0.13085938 0.76150435
		 0.23447952 0.75585938 0.24414063 0.86349565 0.14052048 0.86914063 0.11914063 0.86914063
		 0.005859375 0.86914063 0.005859375 0.75585938 0.11914063 0.75585938 0.23447952 0.86914063
		 0.13085938 0.86349565 0.14052048 0.75585938 0.24414063 0.76150435 0.36914063 0.86914063
		 0.25585938 0.86914063 0.25585938 0.75585938 0.36914063 0.75585938 0.13085938 0.75585938
		 0.24414063 0.75585938 0.24414063 0.86914063 0.13085938 0.86914063 0.13085938 0.75585938
		 0.24414063 0.75585938 0.24414063 0.86914063 0.13085938 0.86914063 0.14776438 0.75585938
		 0.24414063 0.76482522 0.2272356 0.86914063 0.13085938 0.86017478 0.11914063 0.86914063
		 0.005859375 0.86914063 0.005859375 0.75585938 0.11914063 0.75585938 0.24414063 0.86017478;
	setAttr ".uvst[0].uvsp[250:288]" 0.1477644 0.86914063 0.13085938 0.76482522
		 0.22723562 0.75585938 0.36914063 0.86914063 0.25585938 0.86914063 0.25585938 0.75585938
		 0.36914063 0.75585938 0.13085938 0.75585938 0.24414063 0.75585938 0.24414063 0.86914063
		 0.13085938 0.86914063 0.13085938 0.75585938 0.24414063 0.75585938 0.24414063 0.86914063
		 0.13085938 0.86914063 0.50585938 0.75585938 0.61914063 0.75585938 0.61914063 0.86914063
		 0.50585938 0.86914063 0.49414063 0.86914063 0.38085938 0.86914063 0.38085938 0.75585938
		 0.49414063 0.75585938 0.61914063 0.86914063 0.50585938 0.86914063 0.50585938 0.75585938
		 0.61914063 0.75585938 0.74414063 0.86914063 0.63085938 0.86914063 0.63085938 0.75585938
		 0.74414063 0.75585938 0.50597632 0.75585938 0.61914063 0.86350858 0.61902368 0.86914063
		 0.50585938 0.76149142 0.50585938 0.86350858 0.61902368 0.75585938 0.61914063 0.76149142
		 0.50597632 0.86914063;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 118 ".vt[0:117]"  8 0 13.85640621 16 0 9.7971748e-16 8 0 -13.85640621
		 -8 0 -13.85640621 -16 0 -2.9391522e-15 -8 0 13.85640621 6 35 10.39230442 12 35 7.3478806e-16
		 6 35 -10.39230442 -6 35 -10.39230442 -12 35 -2.2043643e-15 -6 35 10.39230442 3.5 35 6.062177658
		 7 35 4.2862639e-16 3.5 35 -6.062177658 -3.5 35 -6.062177658 -7 35 -1.2858791e-15
		 -3.5 35 6.062177658 2.75 465 4.76313972 5.5 465 3.3677786e-16 2.75 465 -4.76313972
		 -2.75 465 -4.76313972 -5.5 465 -1.0103336e-15 -2.75 465 4.76313972 -3.5 460.2355957 4.84815598
		 3.5 460.2355957 4.84815598 -3.5 467.12924194 3.63261795 3.5 467.12924194 3.63261795
		 -3.5 449.7644043 -94.84815979 3.5 449.7644043 -94.84815979 -3.5 442.87075806 -93.63261414
		 3.5 442.87075806 -93.63261414 13 425 -72.4833374 26 425 -95 13 425 -117.5166626 -13 425 -117.5166626
		 -26 425 -95 -13 425 -72.4833374 4.5 445 -87.2057724 9 445 -95 4.5 445 -102.7942276
		 -4.5 445 -102.7942276 -9 445 -95 -4.5 445 -87.2057724 3.88908696 414.47372437 -98.88908386
		 0 414.47372437 -100.5 -3.88908696 414.47372437 -98.88908386 -5.49999952 414.47372437 -95
		 -3.88908696 414.47372437 -91.11091614 0 414.47372437 -89.5 3.8890872 414.47372437 -91.11091614
		 5.5 414.47372437 -95 6.73609591 418.5 -101.73609924 0 418.5 -104.52627563 -6.73609591 418.5 -101.73609924
		 -9.5262785 418.5 -95 -6.73609591 418.5 -88.26390076 0 418.5 -85.47372437 6.73609686 418.5 -88.26390076
		 9.52627945 418.5 -95 7.77817392 424 -102.77817535 0 424 -106 -7.77817392 424 -102.77817535
		 -10.99999905 424 -95 -7.77817392 424 -87.22182465 0 424 -84 7.7781744 424 -87.22182465
		 11 424 -95 6.73609591 429.5 -101.73609924 0 429.5 -104.52627563 -6.73609591 429.5 -101.73609924
		 -9.5262785 429.5 -95 -6.73609591 429.5 -88.26390076 0 429.5 -85.47372437 6.73609686 429.5 -88.26390076
		 9.52627945 429.5 -95 3.88908696 433.52627563 -98.88908386 0 433.52627563 -100.5 -3.88908696 433.52627563 -98.88908386
		 -5.49999952 433.52627563 -95 -3.88908696 433.52627563 -91.11091614 0 433.52627563 -89.5
		 3.8890872 433.52627563 -91.11091614 5.5 433.52627563 -95 0 413 -95 0 435 -95 -11 133 -4
		 11 133 -4 -11 167 -4 11 167 -4 -11 167 -16 11 167 -16 -11 133 -16 11 133 -16 -9.81515408 183.65704346 -7
		 8.14099884 182.40142822 -7 -8.14099884 207.59857178 -7 9.81515408 206.34295654 -7
		 -8.14099884 207.59857178 -8 9.81515408 206.34295654 -8 -9.81515408 183.65704346 -8
		 8.14099884 182.40142822 -8 -10.72912979 209.22145081 -6.69999981 3.16651654 210.92762756 -6.69999981
		 -13.1665163 229.072372437 -6.69999981 0.72912979 230.77854919 -6.69999981 -13.1665163 229.072372437 -7.69999981
		 0.72912979 230.77854919 -7.69999981 -10.72912979 209.22145081 -7.69999981 3.16651654 210.92762756 -7.69999981
		 -1.25 415.10275269 328.17160034 1.25 415.10275269 328.17160034 -1.25 417.57839966 328.51953125
		 1.25 417.57839966 328.51953125 -1.25 464.89724731 -8.17160034 1.25 464.89724731 -8.17160034
		 -1.25 462.42160034 -8.51953125 1.25 462.42160034 -8.51953125;
	setAttr -s 202 ".ed";
	setAttr ".ed[0:165]"  0 6 0 6 7 0 7 1 0 1 0 0 7 8 0 8 2 0 2 1 0 8 9 0 9 3 0
		 3 2 0 9 10 0 10 4 0 4 3 0 10 11 0 11 5 0 5 4 0 11 6 0 0 5 0 12 18 0 18 19 0 19 13 0
		 13 12 0 19 20 0 20 14 0 14 13 0 20 21 0 21 15 0 15 14 0 21 22 0 22 16 0 16 15 0 22 23 0
		 23 17 0 17 16 0 23 18 0 12 17 0 24 25 0 26 27 0 28 29 0 30 31 0 24 26 0 25 27 0 26 28 0
		 27 29 0 28 30 0 29 31 0 30 24 0 31 25 0 32 38 0 38 39 0 39 33 0 33 32 0 39 40 0 40 34 0
		 34 33 0 40 41 0 41 35 0 35 34 0 41 42 0 42 36 0 36 35 0 42 43 0 43 37 0 37 36 0 43 38 0
		 32 37 0 44 45 0 45 46 0 46 47 0 47 48 0 48 49 0 49 50 0 50 51 0 51 44 0 52 53 1 53 54 1
		 54 55 1 55 56 1 56 57 1 57 58 1 58 59 1 59 52 1 60 61 1 61 62 1 62 63 1 63 64 1 64 65 1
		 65 66 1 66 67 1 67 60 1 68 69 1 69 70 1 70 71 1 71 72 1 72 73 1 73 74 1 74 75 1 75 68 1
		 76 77 0 77 78 0 78 79 0 79 80 0 80 81 0 81 82 0 82 83 0 83 76 0 44 52 0 45 53 0 46 54 0
		 47 55 0 48 56 0 49 57 0 50 58 0 51 59 0 52 60 0 53 61 0 54 62 0 55 63 0 56 64 0 57 65 0
		 58 66 0 59 67 0 60 68 0 61 69 0 62 70 0 63 71 0 64 72 0 65 73 0 66 74 0 67 75 0 68 76 0
		 69 77 0 70 78 0 71 79 0 72 80 0 73 81 0 74 82 0 75 83 0 84 44 1 84 45 1 84 46 1 84 47 1
		 84 48 1 84 49 1 84 50 1 84 51 1 76 85 1 77 85 1 78 85 1 79 85 1 80 85 1 81 85 1 82 85 1
		 83 85 1 86 87 0 88 89 0 90 91 0 92 93 0 86 88 0 87 89 0 88 90 0 89 91 0 90 92 0 91 93 0
		 92 86 0 93 87 0;
	setAttr ".ed[166:201]" 94 95 0 96 97 0 98 99 0 100 101 0 94 96 0 95 97 0 96 98 0
		 97 99 0 98 100 0 99 101 0 100 94 0 101 95 0 102 103 0 104 105 0 106 107 0 108 109 0
		 102 104 0 103 105 0 104 106 0 105 107 0 106 108 0 107 109 0 108 102 0 109 103 0 110 111 0
		 112 113 0 114 115 0 116 117 0 110 112 0 111 113 0 112 114 0 113 115 0 114 116 0 115 117 0
		 116 110 0 117 111 0;
	setAttr -s 102 -ch 404 ".fc[0:101]" -type "polyFaces" 
		f 4 -4 -3 -2 -1
		mu 0 4 0 1 2 3
		f 4 -7 -6 -5 2
		mu 0 4 4 5 6 7
		f 4 -10 -9 -8 5
		mu 0 4 8 9 10 11
		f 4 -13 -12 -11 8
		mu 0 4 12 13 14 15
		f 4 -16 -15 -14 11
		mu 0 4 16 17 18 19
		f 4 -18 0 -17 14
		mu 0 4 20 21 22 23
		f 6 17 15 12 9 6 3
		mu 0 6 24 25 26 27 28 29
		f 6 16 1 4 7 10 13
		mu 0 6 30 31 32 33 34 35
		f 4 -22 -21 -20 -19
		mu 0 4 36 37 38 39
		f 4 -25 -24 -23 20
		mu 0 4 40 41 42 43
		f 4 -28 -27 -26 23
		mu 0 4 44 45 46 47
		f 4 -31 -30 -29 26
		mu 0 4 48 49 50 51
		f 4 -34 -33 -32 29
		mu 0 4 52 53 54 55
		f 4 -36 18 -35 32
		mu 0 4 56 57 58 59
		f 6 35 33 30 27 24 21
		mu 0 6 60 61 62 63 64 65
		f 6 34 19 22 25 28 31
		mu 0 6 66 67 68 69 70 71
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
		f 4 -52 -51 -50 -49
		mu 0 4 96 97 98 99
		f 4 -55 -54 -53 50
		mu 0 4 100 101 102 103
		f 4 -58 -57 -56 53
		mu 0 4 104 105 106 107
		f 4 -61 -60 -59 56
		mu 0 4 108 109 110 111
		f 4 -64 -63 -62 59
		mu 0 4 112 113 114 115
		f 4 -66 48 -65 62
		mu 0 4 116 117 118 119
		f 6 65 63 60 57 54 51
		mu 0 6 120 121 122 123 124 125
		f 6 64 49 52 55 58 61
		mu 0 6 126 127 128 129 130 131
		f 4 66 107 -75 -107
		mu 0 4 132 133 134 135
		f 4 67 108 -76 -108
		mu 0 4 133 136 137 134
		f 4 68 109 -77 -109
		mu 0 4 136 138 139 137
		f 4 69 110 -78 -110
		mu 0 4 138 140 141 139
		f 4 70 111 -79 -111
		mu 0 4 140 142 143 141
		f 4 71 112 -80 -112
		mu 0 4 142 144 145 143
		f 4 72 113 -81 -113
		mu 0 4 144 146 147 145
		f 4 73 106 -82 -114
		mu 0 4 146 148 149 147
		f 4 74 115 -83 -115
		mu 0 4 135 134 150 151
		f 4 75 116 -84 -116
		mu 0 4 134 137 152 150
		f 4 76 117 -85 -117
		mu 0 4 137 139 153 152
		f 4 77 118 -86 -118
		mu 0 4 139 141 154 153
		f 4 78 119 -87 -119
		mu 0 4 141 143 155 154
		f 4 79 120 -88 -120
		mu 0 4 143 145 156 155
		f 4 80 121 -89 -121
		mu 0 4 145 147 157 156
		f 4 81 114 -90 -122
		mu 0 4 147 149 158 157
		f 4 82 123 -91 -123
		mu 0 4 151 150 159 160
		f 4 83 124 -92 -124
		mu 0 4 150 152 161 159
		f 4 84 125 -93 -125
		mu 0 4 152 153 162 161
		f 4 85 126 -94 -126
		mu 0 4 153 154 163 162
		f 4 86 127 -95 -127
		mu 0 4 154 155 164 163
		f 4 87 128 -96 -128
		mu 0 4 155 156 165 164
		f 4 88 129 -97 -129
		mu 0 4 156 157 166 165
		f 4 89 122 -98 -130
		mu 0 4 157 158 167 166
		f 4 90 131 -99 -131
		mu 0 4 160 159 168 169
		f 4 91 132 -100 -132
		mu 0 4 159 161 170 168
		f 4 92 133 -101 -133
		mu 0 4 161 162 171 170
		f 4 93 134 -102 -134
		mu 0 4 162 163 172 171
		f 4 94 135 -103 -135
		mu 0 4 163 164 173 172
		f 4 95 136 -104 -136
		mu 0 4 164 165 174 173
		f 4 96 137 -105 -137
		mu 0 4 165 166 175 174
		f 4 97 130 -106 -138
		mu 0 4 166 167 176 175
		f 3 -67 -139 139
		mu 0 3 133 132 177
		f 3 -68 -140 140
		mu 0 3 136 133 178
		f 3 -69 -141 141
		mu 0 3 138 136 179
		f 3 -70 -142 142
		mu 0 3 140 138 180
		f 3 -71 -143 143
		mu 0 3 142 140 181
		f 3 -72 -144 144
		mu 0 3 144 142 182
		f 3 -73 -145 145
		mu 0 3 146 144 183
		f 3 -74 -146 138
		mu 0 3 148 146 184
		f 3 98 147 -147
		mu 0 3 169 168 185
		f 3 99 148 -148
		mu 0 3 168 170 186
		f 3 100 149 -149
		mu 0 3 170 171 187
		f 3 101 150 -150
		mu 0 3 171 172 188
		f 3 102 151 -151
		mu 0 3 172 173 189
		f 3 103 152 -152
		mu 0 3 173 174 190
		f 3 104 153 -153
		mu 0 3 174 175 191
		f 3 105 146 -154
		mu 0 3 175 176 192
		f 4 154 159 -156 -159
		mu 0 4 193 194 195 196
		f 4 155 161 -157 -161
		mu 0 4 197 198 199 200
		f 4 156 163 -158 -163
		mu 0 4 201 202 203 204
		f 4 157 165 -155 -165
		mu 0 4 205 206 207 208
		f 4 -166 -164 -162 -160
		mu 0 4 209 210 211 212
		f 4 164 158 160 162
		mu 0 4 213 214 215 216
		f 4 166 171 -168 -171
		mu 0 4 217 218 219 220
		f 4 167 173 -169 -173
		mu 0 4 221 222 223 224
		f 4 168 175 -170 -175
		mu 0 4 225 226 227 228
		f 4 169 177 -167 -177
		mu 0 4 229 230 231 232
		f 4 -178 -176 -174 -172
		mu 0 4 233 234 235 236
		f 4 176 170 172 174
		mu 0 4 237 238 239 240
		f 4 178 183 -180 -183
		mu 0 4 241 242 243 244
		f 4 179 185 -181 -185
		mu 0 4 245 246 247 248
		f 4 180 187 -182 -187
		mu 0 4 249 250 251 252
		f 4 181 189 -179 -189
		mu 0 4 253 254 255 256
		f 4 -190 -188 -186 -184
		mu 0 4 257 258 259 260
		f 4 188 182 184 186
		mu 0 4 261 262 263 264
		f 4 190 195 -192 -195
		mu 0 4 265 266 267 268
		f 4 191 197 -193 -197
		mu 0 4 269 270 271 272
		f 4 192 199 -194 -199
		mu 0 4 273 274 275 276
		f 4 193 201 -191 -201
		mu 0 4 277 278 279 280
		f 4 -202 -200 -198 -196
		mu 0 4 281 282 283 284
		f 4 200 194 196 198
		mu 0 4 285 286 287 288;
	setAttr ".cd" -type "dataPolyComponent" Index_Data Edge 0 ;
	setAttr ".cvd" -type "dataPolyComponent" Index_Data Vertex 0 ;
	setAttr ".pd[0]" -type "dataPolyComponent" Index_Data UV 0 ;
	setAttr ".hfd" -type "dataPolyComponent" Index_Data Face 0 ;
	setAttr ".ndt" 0;
createNode lightLinker -s -n "lightLinker1";
	rename -uid "8440D438-47C3-C2B3-CAD6-5BA54CBD266A";
	setAttr -s 4 ".lnk";
	setAttr -s 4 ".slnk";
createNode displayLayerManager -n "layerManager";
	rename -uid "81759F2A-4EDF-6DC5-556F-4F8D378900A9";
createNode displayLayer -n "defaultLayer";
	rename -uid "50998D09-465E-3DC3-8AF0-3B9D4F21EC86";
	setAttr ".ufem" -type "stringArray" 0  ;
createNode renderLayerManager -n "renderLayerManager";
	rename -uid "05DD1143-4314-BB91-F31A-9FA919B1165E";
createNode renderLayer -n "defaultRenderLayer";
	rename -uid "7AEFEA8E-42DC-DD2A-B10E-2E85A1E1C6A2";
	setAttr ".g" yes;
createNode lambert -n "M_StreetLampPaint";
	rename -uid "255F39A7-4D98-4A9C-1886-3C930E6FBF8B";
	setAttr ".c" -type "float3" 1 1 1 ;
createNode shadingEngine -n "M_StreetLampPaintSG";
	rename -uid "75FF6B0E-4BDF-4ADB-BE3F-F1BA634AA2DA";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo1";
	rename -uid "115BE98C-4C15-4D29-D1E6-9E9DDA7D49A4";
createNode lambert -n "M_Sodium";
	rename -uid "EF555ABD-4856-2004-652D-1BA2804482B2";
	setAttr ".c" -type "float3" 1 0.69999999 0.37 ;
createNode shadingEngine -n "M_SodiumSG";
	rename -uid "5FE5FADA-4168-7E14-7D9C-88889EE45EA1";
	setAttr ".ihi" 0;
	setAttr ".ro" yes;
createNode materialInfo -n "materialInfo2";
	rename -uid "9DF0C9FC-468C-55A6-81AD-C283BA9BBB7D";
createNode groupId -n "groupId1";
	rename -uid "56F1F9C5-44BF-A6BB-E68C-A8AC1354AD8D";
	setAttr ".ihi" 0;
createNode groupId -n "groupId2";
	rename -uid "E67F6602-4EB9-5A39-C9C8-D385692E59F1";
	setAttr ".ihi" 0;
createNode script -n "uiConfigurationScriptNode";
	rename -uid "833DFF03-40A9-0954-6013-9FB705CE9D93";
	setAttr ".b" -type "string" "// Maya Mel UI Configuration File.\n// No UI generated in batch mode.\n";
	setAttr ".st" 3;
createNode script -n "sceneConfigurationScriptNode";
	rename -uid "1DE87F82-45E7-5FDE-0050-EB983DAF9063";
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
connectAttr "groupId1.id" "StreetLampShape.iog.og[0].gid";
connectAttr "M_StreetLampPaintSG.mwc" "StreetLampShape.iog.og[0].gco";
connectAttr "groupId2.id" "StreetLampShape.iog.og[1].gid";
connectAttr "M_SodiumSG.mwc" "StreetLampShape.iog.og[1].gco";
relationship "link" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_StreetLampPaintSG.message" ":defaultLightSet.message";
relationship "link" ":lightLinker1" "M_SodiumSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialShadingGroup.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" ":initialParticleSE.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_StreetLampPaintSG.message" ":defaultLightSet.message";
relationship "shadowLink" ":lightLinker1" "M_SodiumSG.message" ":defaultLightSet.message";
connectAttr "layerManager.dli[0]" "defaultLayer.id";
connectAttr "renderLayerManager.rlmi[0]" "defaultRenderLayer.rlid";
connectAttr "M_StreetLampPaint.oc" "M_StreetLampPaintSG.ss";
connectAttr "StreetLampShape.iog.og[0]" "M_StreetLampPaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_StreetLampPaintSG.gn" -na;
connectAttr "M_StreetLampPaintSG.msg" "materialInfo1.sg";
connectAttr "M_Sodium.oc" "M_SodiumSG.ss";
connectAttr "StreetLampShape.iog.og[1]" "M_SodiumSG.dsm" -na;
connectAttr "groupId2.msg" "M_SodiumSG.gn" -na;
connectAttr "M_SodiumSG.msg" "materialInfo2.sg";
connectAttr "M_StreetLampPaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_SodiumSG.pa" ":renderPartition.st" -na;
connectAttr "M_StreetLampPaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_Sodium.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of StreetLamp.ma
