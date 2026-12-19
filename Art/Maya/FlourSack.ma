//Maya ASCII 2026 scene
//Name: FlourSack.ma
//Last modified: Sat, Dec 19, 2026 10:46:48 PM
//Codeset: 1252
requires maya "2026";
currentUnit -l centimeter -a degree -t film;
fileInfo "application" "maya";
fileInfo "product" "Maya 2026";
fileInfo "version" "2026";
fileInfo "cutIdentifier" "202510291147-60ec9eda33";
fileInfo "osv" "Windows 11 Home Single Language v2009 (Build: 26300)";
fileInfo "UUID" "E7641011-4A5C-7886-4C9B-4DAE35BA3536";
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
createNode transform -n "FlourSack";
	rename -uid "3AD5D08D-491D-BF04-B3BA-75AC8A3262D7";
createNode mesh -n "FlourSackShape" -p "FlourSack";
	rename -uid "56DC42B8-49F2-7957-3AAD-15A0C63EBAE2";
	setAttr -k off ".v";
	setAttr ".iog[0].og[0].gcl" -type "componentList" 1 "f[0:69]";
	setAttr ".vir" yes;
	setAttr ".vif" yes;
	setAttr -s 6 ".gtag";
	setAttr ".gtag[0].gtagnm" -type "string" "back";
	setAttr ".gtag[0].gtagcmp" -type "componentList" 1 "f[66]";
	setAttr ".gtag[1].gtagnm" -type "string" "bottom";
	setAttr ".gtag[1].gtagcmp" -type "componentList" 1 "f[67]";
	setAttr ".gtag[2].gtagnm" -type "string" "front";
	setAttr ".gtag[2].gtagcmp" -type "componentList" 1 "f[64]";
	setAttr ".gtag[3].gtagnm" -type "string" "left";
	setAttr ".gtag[3].gtagcmp" -type "componentList" 1 "f[69]";
	setAttr ".gtag[4].gtagnm" -type "string" "right";
	setAttr ".gtag[4].gtagcmp" -type "componentList" 1 "f[68]";
	setAttr ".gtag[5].gtagnm" -type "string" "top";
	setAttr ".gtag[5].gtagcmp" -type "componentList" 1 "f[65]";
	setAttr ".uvst[0].uvsn" -type "string" "map1";
	setAttr -s 272 ".uvst[0].uvsp";
	setAttr ".uvst[0].uvsp[0:249]" -type "float2" 0.59346533 0.42675781 0.60530549
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.59000701 0.42675781 0.60184717
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.61083984 0.43859801 0.61670023
		 0.42675781 0.63134766 0.42675781 0.6211971 0.44726563 0.61670023 0.44726563 0.61083984
		 0.43542543 0.6211971 0.42675781 0.63134766 0.44726563 0.59346533 0.42675781 0.60530549
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.59000701 0.42675781 0.60184717
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.63134766 0.43542543 0.62548727
		 0.44726563 0.61083984 0.44726563 0.6209904 0.42675781 0.62548727 0.42675781 0.63134766
		 0.43859801 0.6209904 0.44726563 0.61083984 0.42675781 0.58932424 0.42675781 0.60708451
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58822799 0.42675781 0.60598826
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58795738 0.42675781 0.60571766
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58959484 0.42675781 0.60735512
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58932424 0.42675781 0.60708451
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58822799 0.42675781 0.60598826
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58795738 0.42675781 0.60571766
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58959484 0.42675781 0.60735512
		 0.42675781 0.60791016 0.44726563 0.58740234 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60708451 0.44726563 0.58932424 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60598826 0.44726563 0.58822799 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60571766 0.44726563 0.58795738 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60735512 0.44726563 0.58959484 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60708451 0.44726563 0.58932424 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60598826 0.44726563 0.58822799 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60571766 0.44726563 0.58795738 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60735512 0.44726563 0.58959484 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60530549 0.44726563 0.59346533 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60184717 0.44726563 0.59000701 0.44726563 0.5743221 0.42675781 0.58447266
		 0.44726563 0.56982523 0.44726563 0.56396484 0.43542543 0.58447266 0.42675781 0.5743221
		 0.44726563 0.56396484 0.43859801 0.56982523 0.42675781 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60530549 0.44726563 0.59346533 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.60184717 0.44726563 0.59000701 0.44726563 0.5741154 0.44726563 0.56396484
		 0.42675781 0.57861227 0.42675781 0.58447266 0.43859801 0.56396484 0.44726563 0.5741154
		 0.42675781 0.58447266 0.43542543 0.57861227 0.44726563 0.63134766 0.44726563 0.61083984
		 0.44125903 0.63134766 0.42675781 0.63134766 0.44125903 0.61083984 0.44726563 0.61083984
		 0.42675781 0.63134766 0.42675781 0.62534106 0.44726563 0.61083984 0.42675781 0.62534106
		 0.42675781 0.63134766 0.44726563 0.61083984 0.44726563 0.61083984 0.42675781 0.63134766
		 0.43276441 0.61083984 0.44726563 0.61083984 0.43276441 0.63134766 0.42675781 0.63134766
		 0.44726563 0.61083984 0.44726563 0.61684644 0.42675781 0.63134766 0.44726563 0.61684644
		 0.44726563 0.61083984 0.42675781 0.63134766 0.42675781 0.56396484 0.43276441 0.58447266
		 0.42675781 0.58447266 0.44726563 0.56396484 0.42675781 0.58447266 0.43276441 0.56396484
		 0.44726563 0.57846606 0.42675781 0.58447266 0.44726563 0.56396484 0.44726563 0.58447266
		 0.42675781 0.57846606 0.44726563 0.56396484 0.42675781 0.58447266 0.44125903 0.56396484
		 0.44726563 0.56396484 0.42675781 0.58447266 0.44726563 0.56396484 0.44125903 0.58447266
		 0.42675781 0.56997144 0.44726563 0.56396484 0.42675781 0.58447266 0.42675781 0.56396484
		 0.44726563 0.56997144 0.42675781 0.58447266 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.58740234 0.42675781 0.60791016
		 0.42675781 0.6027832 0.44726563 0.5925293 0.44726563 0.6159668 0.42675781 0.6262207
		 0.42675781 0.63134766 0.43701172 0.6262207 0.44726563 0.6159668 0.44726563 0.61083984
		 0.43701172 0.5793457 0.44726563 0.5690918 0.44726563 0.56396484 0.43701172 0.5690918
		 0.42675781 0.5793457 0.42675781 0.58447266 0.43701172 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.93505859 0.54394531 0.95556641
		 0.54394531 0.95556641 0.56445313 0.93505859 0.56445313 0.96362305 0.54394531 0.97387695
		 0.54394531 0.97900391 0.55419922 0.97387695 0.56445313 0.96362305 0.56445313 0.95849609
		 0.55419922 0.92700195 0.56445313 0.91674805 0.56445313 0.91162109 0.55419922 0.91674805
		 0.54394531 0.92700195 0.54394531 0.93212891 0.55419922 0.30615234 0.42675781 0.32666016
		 0.42675781;
	setAttr ".uvst[0].uvsp[250:271]" 0.32666016 0.44726563 0.30615234 0.44726563
		 0.30322266 0.44726563 0.28271484 0.44726563 0.28271484 0.42675781 0.30322266 0.42675781
		 0.32666016 0.44726563 0.30615234 0.44726563 0.30615234 0.42675781 0.32666016 0.42675781
		 0.35009766 0.44726563 0.32958984 0.44726563 0.32958984 0.42675781 0.35009766 0.42675781
		 0.30615234 0.42675781 0.32666016 0.42675781 0.32666016 0.44726563 0.30615234 0.44726563
		 0.30615234 0.42675781 0.32666016 0.42675781 0.32666016 0.44726563 0.30615234 0.44726563;
	setAttr ".cuvs" -type "string" "map1";
	setAttr ".dcc" -type "string" "Diffuse";
	setAttr ".covm[0]"  0 1 1;
	setAttr ".cdvm[0]"  0 1 1;
	setAttr -s 74 ".vt[0:73]"  14.14213371 1.42116547 -10.60659981 0 1.42116547 -14.99999619
		 -14.14213371 1.42116547 -10.60659981 -19.99999619 1.42116547 0 -14.14213371 1.42116547 10.60659981
		 0 1.42116547 15 14.14213562 1.42116547 10.60660172 20 1.42116547 0 24.49489594 13.5 -18.37117386
		 0 13.5 -25.98076248 -24.49489594 13.5 -18.37117386 -34.6410141 13.5 0 -24.49489594 13.5 18.37117386
		 0 13.5 25.98076248 24.49489975 13.5 18.37117386 34.64101791 13.5 0 28.28426743 30 -21.21319962
		 0 30 -29.99999237 -28.28426743 30 -21.21319962 -39.99999237 30 0 -28.28426743 30 21.21319962
		 0 30 30 28.28427124 30 21.21320343 40 30 0 24.49489594 46.5 -18.37117386 0 46.5 -25.98076248
		 -24.49489594 46.5 -18.37117386 -34.6410141 46.5 0 -24.49489594 46.5 18.37117386 0 46.5 25.98076248
		 24.49489975 46.5 18.37117386 34.64101791 46.5 0 14.14213371 58.57883835 -10.60659981
		 0 58.57883835 -14.99999619 -14.14213371 58.57883835 -10.60659981 -19.99999619 58.57883835 0
		 -14.14213371 58.57883835 10.60659981 0 58.57883835 15 14.14213562 58.57883835 10.60660172
		 20 58.57883835 0 0 -3 0 0 63 0 6 58 10.39230442 12 58 7.3478806e-16 6 58 -10.39230442
		 -6 58 -10.39230442 -12 58 -2.2043643e-15 -6 58 10.39230442 3 74 5.19615221 6 74 3.6739403e-16
		 3 74 -5.19615221 -3 74 -5.19615221 -6 74 -1.1021821e-15 -3 74 5.19615221 4 60 6.92820311
		 8 60 4.8985874e-16 4 60 -6.92820311 -4 60 -6.92820311 -8 60 -1.4695761e-15 -4 60 6.92820311
		 4 64 6.92820311 8 64 4.8985874e-16 4 64 -6.92820311 -4 64 -6.92820311 -8 64 -1.4695761e-15
		 -4 64 6.92820311 -17 22 -29 17 22 -29 -17 42 -29 17 42 -29 -17 42 -31 17 42 -31 -17 22 -31
		 17 22 -31;
	setAttr -s 136 ".ed[0:135]"  0 1 0 1 2 0 2 3 1 3 4 1 4 5 0 5 6 0 6 7 1
		 7 0 1 8 9 1 9 10 1 10 11 0 11 12 0 12 13 1 13 14 1 14 15 0 15 8 0 16 17 1 17 18 1
		 18 19 0 19 20 0 20 21 1 21 22 1 22 23 0 23 16 0 24 25 1 25 26 1 26 27 0 27 28 0 28 29 1
		 29 30 1 30 31 0 31 24 0 32 33 0 33 34 0 34 35 1 35 36 1 36 37 0 37 38 0 38 39 1 39 32 1
		 0 8 0 1 9 1 2 10 0 3 11 0 4 12 0 5 13 1 6 14 0 7 15 0 8 16 0 9 17 0 10 18 0 11 19 0
		 12 20 0 13 21 0 14 22 0 15 23 0 16 24 0 17 25 0 18 26 0 19 27 0 20 28 0 21 29 0 22 30 0
		 23 31 0 24 32 0 25 33 1 26 34 0 27 35 0 28 36 0 29 37 1 30 38 0 31 39 0 40 0 1 40 1 1
		 40 2 1 40 3 1 40 4 1 40 5 1 40 6 1 40 7 1 32 41 1 33 41 1 34 41 1 35 41 1 36 41 1
		 37 41 1 38 41 1 39 41 1 42 48 0 48 49 0 49 43 0 43 42 0 49 50 0 50 44 0 44 43 0 50 51 0
		 51 45 0 45 44 0 51 52 0 52 46 0 46 45 0 52 53 0 53 47 0 47 46 0 53 48 0 42 47 0 54 60 0
		 60 61 0 61 55 0 55 54 0 61 62 0 62 56 0 56 55 0 62 63 0 63 57 0 57 56 0 63 64 0 64 58 0
		 58 57 0 64 65 0 65 59 0 59 58 0 65 60 0 54 59 0 66 67 0 68 69 0 70 71 0 72 73 0 66 68 0
		 67 69 0 68 70 0 69 71 0 70 72 0 71 73 0 72 66 0 73 67 0;
	setAttr -s 70 -ch 272 ".fc[0:69]" -type "polyFaces" 
		f 4 0 41 -9 -41
		mu 0 4 0 1 2 3
		f 4 1 42 -10 -42
		mu 0 4 4 5 6 7
		f 4 2 43 -11 -43
		mu 0 4 8 9 10 11
		f 4 3 44 -12 -44
		mu 0 4 12 13 14 15
		f 4 4 45 -13 -45
		mu 0 4 16 17 18 19
		f 4 5 46 -14 -46
		mu 0 4 20 21 22 23
		f 4 6 47 -15 -47
		mu 0 4 24 25 26 27
		f 4 7 40 -16 -48
		mu 0 4 28 29 30 31
		f 4 8 49 -17 -49
		mu 0 4 32 33 34 35
		f 4 9 50 -18 -50
		mu 0 4 36 37 38 39
		f 4 10 51 -19 -51
		mu 0 4 40 41 42 43
		f 4 11 52 -20 -52
		mu 0 4 44 45 46 47
		f 4 12 53 -21 -53
		mu 0 4 48 49 50 51
		f 4 13 54 -22 -54
		mu 0 4 52 53 54 55
		f 4 14 55 -23 -55
		mu 0 4 56 57 58 59
		f 4 15 48 -24 -56
		mu 0 4 60 61 62 63
		f 4 16 57 -25 -57
		mu 0 4 64 65 66 67
		f 4 17 58 -26 -58
		mu 0 4 68 69 70 71
		f 4 18 59 -27 -59
		mu 0 4 72 73 74 75
		f 4 19 60 -28 -60
		mu 0 4 76 77 78 79
		f 4 20 61 -29 -61
		mu 0 4 80 81 82 83
		f 4 21 62 -30 -62
		mu 0 4 84 85 86 87
		f 4 22 63 -31 -63
		mu 0 4 88 89 90 91
		f 4 23 56 -32 -64
		mu 0 4 92 93 94 95
		f 4 24 65 -33 -65
		mu 0 4 96 97 98 99
		f 4 25 66 -34 -66
		mu 0 4 100 101 102 103
		f 4 26 67 -35 -67
		mu 0 4 104 105 106 107
		f 4 27 68 -36 -68
		mu 0 4 108 109 110 111
		f 4 28 69 -37 -69
		mu 0 4 112 113 114 115
		f 4 29 70 -38 -70
		mu 0 4 116 117 118 119
		f 4 30 71 -39 -71
		mu 0 4 120 121 122 123
		f 4 31 64 -40 -72
		mu 0 4 124 125 126 127
		f 3 -1 -73 73
		mu 0 3 128 129 130
		f 3 -2 -74 74
		mu 0 3 131 132 133
		f 3 -3 -75 75
		mu 0 3 134 135 136
		f 3 -4 -76 76
		mu 0 3 137 138 139
		f 3 -5 -77 77
		mu 0 3 140 141 142
		f 3 -6 -78 78
		mu 0 3 143 144 145
		f 3 -7 -79 79
		mu 0 3 146 147 148
		f 3 -8 -80 72
		mu 0 3 149 150 151
		f 3 32 81 -81
		mu 0 3 152 153 154
		f 3 33 82 -82
		mu 0 3 155 156 157
		f 3 34 83 -83
		mu 0 3 158 159 160
		f 3 35 84 -84
		mu 0 3 161 162 163
		f 3 36 85 -85
		mu 0 3 164 165 166
		f 3 37 86 -86
		mu 0 3 167 168 169
		f 3 38 87 -87
		mu 0 3 170 171 172
		f 3 39 80 -88
		mu 0 3 173 174 175
		f 4 -92 -91 -90 -89
		mu 0 4 176 177 178 179
		f 4 -95 -94 -93 90
		mu 0 4 180 181 182 183
		f 4 -98 -97 -96 93
		mu 0 4 184 185 186 187
		f 4 -101 -100 -99 96
		mu 0 4 188 189 190 191
		f 4 -104 -103 -102 99
		mu 0 4 192 193 194 195
		f 4 -106 88 -105 102
		mu 0 4 196 197 198 199
		f 6 105 103 100 97 94 91
		mu 0 6 200 201 202 203 204 205
		f 6 104 89 92 95 98 101
		mu 0 6 206 207 208 209 210 211
		f 4 -110 -109 -108 -107
		mu 0 4 212 213 214 215
		f 4 -113 -112 -111 108
		mu 0 4 216 217 218 219
		f 4 -116 -115 -114 111
		mu 0 4 220 221 222 223
		f 4 -119 -118 -117 114
		mu 0 4 224 225 226 227
		f 4 -122 -121 -120 117
		mu 0 4 228 229 230 231
		f 4 -124 106 -123 120
		mu 0 4 232 233 234 235
		f 6 123 121 118 115 112 109
		mu 0 6 236 237 238 239 240 241
		f 6 122 107 110 113 116 119
		mu 0 6 242 243 244 245 246 247
		f 4 124 129 -126 -129
		mu 0 4 248 249 250 251
		f 4 125 131 -127 -131
		mu 0 4 252 253 254 255
		f 4 126 133 -128 -133
		mu 0 4 256 257 258 259
		f 4 127 135 -125 -135
		mu 0 4 260 261 262 263
		f 4 -136 -134 -132 -130
		mu 0 4 264 265 266 267
		f 4 134 128 130 132
		mu 0 4 268 269 270 271;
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
	rename -uid "35CBEFEA-4C7C-8E9B-1ED0-B8A0DEF18B45";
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
connectAttr "groupId1.id" "FlourSackShape.iog.og[0].gid";
connectAttr "M_BakeryPaintSG.mwc" "FlourSackShape.iog.og[0].gco";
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
connectAttr "FlourSackShape.iog.og[0]" "M_BakeryPaintSG.dsm" -na;
connectAttr "groupId1.msg" "M_BakeryPaintSG.gn" -na;
connectAttr "M_BakeryPaintSG.msg" "materialInfo1.sg";
connectAttr "M_WindowWarm.oc" "M_WindowWarmSG.ss";
connectAttr "M_WindowWarmSG.msg" "materialInfo2.sg";
connectAttr "M_BakeryPaintSG.pa" ":renderPartition.st" -na;
connectAttr "M_WindowWarmSG.pa" ":renderPartition.st" -na;
connectAttr "M_BakeryPaint.msg" ":defaultShaderList1.s" -na;
connectAttr "M_WindowWarm.msg" ":defaultShaderList1.s" -na;
connectAttr "defaultRenderLayer.msg" ":defaultRenderingList1.r" -na;
// End of FlourSack.ma
