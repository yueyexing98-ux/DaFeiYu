# 船上图鉴的鱼获尺寸

每条新鱼获都有一对固定的长度和体重。先按物种抽取长度，再由体型曲线算出体重。长度相同的个体可以有至多约 9.5% 的体况差异。超过体重上限的组合会先缩小可抽的长度范围。尺寸与物种抽选、稀有度、上钩时间、售价、美术大小相互独立。

## 资料与口径

- 逐项核对 NOAA Fisheries 物种页和 FishBase 的 Size / Weight / Age 与 Bayesian length-weight。表格里的中文名链接到 NOAA，拉丁学名链接到有相应参数的 FishBase 页面。文献口径含全长 TL、叉长 FL、标准长 SL 和盘宽 WD，游戏使用估计的身体全长，不将这些单位口径等同。
- 下表是游戏取值。其中三段长度依次为下限、分布中心和上限，体重为游戏硬上限。范围参考了物种资料，主动收窄了极端值。数值不代表野外最小值、平均值或纪录。
- 58 种鱼参考 FishBase 的估算参数，按 W（克）= a × L（厘米）^b 计算，含基于近缘体型的估计。月亮鱼的直径不作体长。巨型蝠鲼以 FishBase 的全长估计式生成，NOAA 的 26 英尺是翼展，[密歇根大学 ADW](https://animaldiversity.org/accounts/Manta_birostris/) 的体重数据和 [Oceana](https://oceana.org/marine-life/giant-manta-ray/) 的大个体数据用于核对量级。大白鲨的零体重字段按缺值处理。大齿锯鳐缺少可靠的最大体重，选用了较保守的长度和质量上限。
- 大西洋鲟、墨西哥湾鲟和八种鲸使用同种体型近似的三次曲线。利用下表的游戏锚点计算 a。两种鲟的锚点来自 NOAA 公布的长度和质量上限，两个上限不一定来自同一个体。鲸的锚点在 NOAA 给出的参考范围内选取，吨按美制短吨折算，游戏显示为公吨。独角鲸长度不含长牙。鲸类为海洋哺乳动物。
- 各物种最长与最重单独记录，可能属于不同个体。先前版本未测量的鱼不会补造数据。鱼筐从最新个体开始展示。同一品种同时有新旧鱼获时，翻页标号包含全部库存，翻到旧鱼时会显示「旧鱼获暂无尺寸记录」。按品种售卖时从最早入筐的个体扣除，先清旧库存，卖鱼不会抹掉图鉴纪录。
- 当前存档为 `island-v7.json`，记录种子、各物种测量序号与两项最高纪录，可按需还原每条已测量的鱼获。兼容读取正式版 v1 至 v6 存档，首次成功保存时写入新版本，保留原文件。

| 编号 | 物种与 NOAA 资料 | 学名及参数来源 | 长度 cm | 体重上限 kg | a | b | 曲线依据 |
|---|---|---|---|---|---|---|---|
| 0 | [条纹鲈](https://www.fisheries.noaa.gov/species/atlantic-striped-bass) | [Morone saxatilis](https://www.fishbase.se/summary/Morone-saxatilis.html) | 30 – 63 – 132 | 34 | 0.00933 | 3.05 | FishBase 长重估计 |
| 1 | [虹鳟](https://www.fisheries.noaa.gov/species/steelhead-trout) | [Oncorhynchus mykiss](https://www.fishbase.se/summary/Oncorhynchus-mykiss.html) | 24 – 53 – 100 | 13.5 | 0.00933 | 3.03 | FishBase 长重估计 |
| 2 | [大西洋鲟](https://www.fisheries.noaa.gov/species/atlantic-sturgeon) | Acipenser oxyrinchus | 82 – 170 – 393 | 360 | 0.004670106 | 3 | 估算锚点 426.72 cm、362.87 kg |
| 3 | [黑海鲈](https://www.fisheries.noaa.gov/species/black-sea-bass) | [Centropristis striata](https://www.fishbase.se/summary/Centropristis-striata.html) | 19 – 31 – 60 | 4 | 0.01148 | 3.04 | FishBase 长重估计 |
| 4 | [红鲷](https://www.fisheries.noaa.gov/species/red-snapper) | [Lutjanus campechanus](https://www.fishbase.se/summary/Lutjanus-campechanus.html) | 26 – 54 – 98 | 22 | 0.01479 | 2.96 | FishBase 长重估计 |
| 5 | [鲯鳅](https://www.fisheries.noaa.gov/species/pacific-mahimahi) | [Coryphaena hippurus](https://www.fishbase.se/summary/Coryphaena-hippurus.html) | 40 – 97 – 174 | 39 | 0.01175 | 2.88 | FishBase 长重估计 |
| 6 | [月亮鱼](https://www.fisheries.noaa.gov/species/opah) | [Lampris guttatus](https://www.fishbase.se/summary/Lampris-guttatus.html) | 53 – 113 – 137 | 75 | 0.01995 | 3.01 | FishBase 长重估计 |
| 7 | [黄鳍金枪鱼](https://www.fisheries.noaa.gov/species/atlantic-yellowfin-tuna) | [Thunnus albacares](https://www.fishbase.se/summary/Thunnus-albacares.html) | 45 – 118 – 216 | 180 | 0.01413 | 3.03 | FishBase 长重估计 |
| 8 | [剑鱼](https://www.fisheries.noaa.gov/species/north-atlantic-swordfish) | [Xiphias gladius](https://www.fishbase.se/summary/Xiphias-gladius.html) | 95 – 224 – 361 | 520 | 0.0038 | 3.14 | FishBase 长重估计 |
| 9 | [大西洋鲱](https://www.fisheries.noaa.gov/species/atlantic-herring) | [Clupea harengus](https://www.fishbase.se/summary/Clupea-harengus.html) | 15 – 26 – 36 | 0.48 | 0.0055 | 3.1 | FishBase 长重估计 |
| 10 | [油胡瓜鱼](https://www.fisheries.noaa.gov/species/eulachon) | [Thaleichthys pacificus](https://www.fishbase.se/summary/Thaleichthys-pacificus.html) | 12 – 20 – 31 | 0.24 | 0.00372 | 3.17 | FishBase 长重估计 |
| 11 | [太平洋沙丁鱼](https://www.fisheries.noaa.gov/species/pacific-sardine) | [Sardinops sagax](https://www.fishbase.se/summary/Sardinops-sagax.html) | 13 – 21 – 33 | 0.48 | 0.00776 | 3.1 | FishBase 长重估计 |
| 12 | [蓝鱼](https://www.fisheries.noaa.gov/species/bluefish) | [Pomatomus saltatrix](https://www.fishbase.se/summary/Pomatomus-saltatrix.html) | 25 – 59 – 99 | 14 | 0.01072 | 2.97 | FishBase 长重估计 |
| 13 | [大西洋鲑](https://www.fisheries.noaa.gov/species/atlantic-salmon) | [Salmo salar](https://www.fishbase.se/summary/Salmo-salar.html) | 37 – 82 – 134 | 34 | 0.01023 | 3.03 | FishBase 长重估计 |
| 14 | [夏鲆](https://www.fisheries.noaa.gov/species/summer-flounder) | [Paralichthys dentatus](https://www.fishbase.se/summary/Paralichthys-dentatus.html) | 27 – 48 – 90 | 11.5 | 0.00603 | 3.16 | FishBase 长重估计 |
| 15 | [粉红鲑](https://www.fisheries.noaa.gov/species/pink-salmon) | [Oncorhynchus gorbuscha](https://www.fishbase.se/summary/Oncorhynchus-gorbuscha.html) | 28 – 49 – 73 | 6.9 | 0.01148 | 3.08 | FishBase 长重估计 |
| 16 | [帝王鲑](https://www.fisheries.noaa.gov/species/chinook-salmon) | [Oncorhynchus tshawytscha](https://www.fishbase.se/summary/Oncorhynchus-tshawytscha.html) | 49 – 85 – 141 | 58 | 0.01047 | 3.04 | FishBase 长重估计 |
| 17 | [军曹鱼](https://www.fisheries.noaa.gov/species/cobia) | [Rachycentron canadum](https://www.fishbase.se/summary/Rachycentron-canadum.html) | 42 – 105 – 178 | 45 | 0.0049 | 3.11 | FishBase 长重估计 |
| 18 | [绿鲟](https://www.fisheries.noaa.gov/species/green-sturgeon) | [Acipenser medirostris](https://www.fishbase.se/summary/Acipenser-medirostris.html) | 81 – 142 – 249 | 158 | 0.00295 | 3.18 | FishBase 长重估计 |
| 19 | [短吻鲟](https://www.fisheries.noaa.gov/species/shortnose-sturgeon) | [Acipenser brevirostrum](https://www.fishbase.se/summary/Acipenser-brevirostrum.html) | 35 – 79 – 131 | 22 | 0.00316 | 3.19 | FishBase 长重估计 |
| 20 | [大齿锯鳐](https://www.fisheries.noaa.gov/species/largetooth-sawfish) | [Pristis pristis](https://www.fishbase.se/summary/Pristis-pristis.html) | 105 – 248 – 442 | 580 | 0.00501 | 3.05 | FishBase 长重估计 |
| 21 | [菱鲷](https://www.fisheries.noaa.gov/species/scup) | [Stenotomus chrysops](https://www.fishbase.se/summary/Stenotomus-chrysops.html) | 14 – 25 – 43 | 1.8 | 0.01698 | 3.02 | FishBase 长重估计 |
| 22 | [灰鳞鲀](https://www.fisheries.noaa.gov/species/gray-triggerfish) | [Balistes capriscus](https://www.fishbase.se/summary/Balistes-capriscus.html) | 24 – 42 – 64 | 5.8 | 0.02239 | 2.88 | FishBase 长重估计 |
| 23 | [朱红笛鲷](https://www.fisheries.noaa.gov/species/vermilion-snapper) | [Rhomboplites aurorubens](https://www.fishbase.se/summary/Rhomboplites-aurorubens.html) | 21 – 34 – 58 | 3.1 | 0.01514 | 2.95 | FishBase 长重估计 |
| 24 | [高体鰤](https://www.fisheries.noaa.gov/species/greater-amberjack) | [Seriola dumerili](https://www.fishbase.se/summary/Seriola-dumerili.html) | 49 – 98 – 178 | 75 | 0.01778 | 2.91 | FishBase 长重估计 |
| 25 | [黄尾笛鲷](https://www.fisheries.noaa.gov/species/yellowtail-snapper) | [Ocyurus chrysurus](https://www.fishbase.se/summary/Ocyurus-chrysurus.html) | 20 – 37 – 65 | 4 | 0.01514 | 2.95 | FishBase 长重估计 |
| 26 | [黑石斑鱼](https://www.fisheries.noaa.gov/species/black-grouper) | [Mycteroperca bonaci](https://www.fishbase.se/summary/Mycteroperca-bonaci.html) | 41 – 83 – 143 | 80 | 0.01047 | 3.05 | FishBase 长重估计 |
| 27 | [金丝平鲉](https://www.fisheries.noaa.gov/species/canary-rockfish) | [Sebastes pinniger](https://www.fishbase.se/summary/Sebastes-pinniger.html) | 20 – 41 – 67 | 4.4 | 0.01 | 3.09 | FishBase 长重估计 |
| 28 | [红石斑鱼](https://www.fisheries.noaa.gov/species/red-grouper) | [Epinephelus morio](https://www.fishbase.se/summary/Epinephelus-morio.html) | 29 – 58 – 116 | 22 | 0.01445 | 3.01 | FishBase 长重估计 |
| 29 | [金方头鱼](https://www.fisheries.noaa.gov/species/golden-tilefish) | [Lopholatilus chamaeleonticeps](https://www.fishbase.se/summary/Lopholatilus-chamaeleonticeps.html) | 35 – 76 – 121 | 28 | 0.00776 | 3.11 | FishBase 长重估计 |
| 30 | [黄眼平鲉](https://www.fisheries.noaa.gov/species/yelloweye-rockfish) | [Sebastes ruberrimus](https://www.fishbase.se/summary/Sebastes-ruberrimus.html) | 26 – 59 – 99 | 17.5 | 0.01 | 3.09 | FishBase 长重估计 |
| 31 | [美洲鮟鱇](https://www.fisheries.noaa.gov/species/monkfish) | [Lophius americanus](https://www.fishbase.se/summary/Lophius-americanus.html) | 38 – 75 – 114 | 22 | 0.0138 | 2.99 | FishBase 长重估计 |
| 32 | [路氏双髻鲨](https://www.fisheries.noaa.gov/species/scalloped-hammerhead-shark) | [Sphyrna lewini](https://www.fishbase.se/summary/Sphyrna-lewini.html) | 95 – 219 – 301 | 150 | 0.00347 | 3.1 | FishBase 长重估计 |
| 33 | [大西洋鲭](https://www.fisheries.noaa.gov/species/atlantic-mackerel) | [Scomber scombrus](https://www.fishbase.se/summary/Scomber-scombrus.html) | 18 – 32 – 42 | 0.99 | 0.00631 | 3.07 | FishBase 长重估计 |
| 34 | [大西洋鳕](https://www.fisheries.noaa.gov/species/atlantic-cod) | [Gadus morhua](https://www.fishbase.se/summary/Gadus-morhua.html) | 35 – 79 – 183 | 92 | 0.00676 | 3.08 | FishBase 长重估计 |
| 35 | [黑线鳕](https://www.fisheries.noaa.gov/species/haddock) | [Melanogrammus aeglefinus](https://www.fishbase.se/summary/Melanogrammus-aeglefinus.html) | 25 – 54 – 98 | 13.5 | 0.00661 | 3.08 | FishBase 长重估计 |
| 36 | [裸盖鱼](https://www.fisheries.noaa.gov/species/sablefish) | [Anoplopoma fimbria](https://www.fishbase.se/summary/Anoplopoma-fimbria.html) | 37 – 70 – 99 | 12 | 0.01096 | 2.99 | FishBase 长重估计 |
| 37 | [刺鲅](https://www.fisheries.noaa.gov/species/atlantic-wahoo) | [Acanthocybium solandri](https://www.fishbase.se/summary/Acanthocybium-solandri.html) | 54 – 124 – 209 | 71 | 0.00288 | 3.16 | FishBase 长重估计 |
| 38 | [太平洋大比目鱼](https://www.fisheries.noaa.gov/species/pacific-halibut) | [Hippoglossus stenolepis](https://www.fishbase.se/summary/Hippoglossus-stenolepis.html) | 65 – 128 – 242 | 330 | 0.00631 | 3.14 | FishBase 长重估计 |
| 39 | [白斑角鲨](https://www.fisheries.noaa.gov/species/atlantic-spiny-dogfish) | [Squalus acanthias](https://www.fishbase.se/summary/Squalus-acanthias.html) | 45 – 84 – 121 | 9 | 0.00288 | 3.07 | FishBase 长重估计 |
| 40 | [蓝鳍金枪鱼](https://www.fisheries.noaa.gov/species/pacific-bluefin-tuna) | [Thunnus orientalis](https://www.fishbase.se/summary/Thunnus-orientalis.html) | 80 – 173 – 282 | 440 | 0.01349 | 3.03 | FishBase 长重估计 |
| 41 | [短鳍鲭鲨](https://www.fisheries.noaa.gov/species/atlantic-shortfin-mako-shark) | [Isurus oxyrinchus](https://www.fishbase.se/summary/Isurus-oxyrinchus.html) | 137 – 253 – 389 | 490 | 0.00646 | 3.03 | FishBase 长重估计 |
| 42 | [条纹马林鱼](https://www.fisheries.noaa.gov/species/striped-marlin) | [Kajikia audax](https://www.fishbase.se/summary/Kajikia-audax.html) | 151 – 218 – 262 | 210 | 0.0055 | 3.15 | FishBase 长重估计 |
| 43 | [长尾鲨](https://www.fisheries.noaa.gov/species/pacific-common-thresher-shark) | [Alopias vulpinus](https://www.fishbase.se/summary/Alopias-vulpinus.html) | 180 – 354 – 443 | 340 | 0.00832 | 2.86 | FishBase 长重估计 |
| 44 | [蓝马林鱼](https://www.fisheries.noaa.gov/species/pacific-blue-marlin) | [Makaira nigricans](https://www.fishbase.se/summary/Makaira-nigricans.html) | 180 – 307 – 409 | 620 | 0.00427 | 3.12 | FishBase 长重估计 |
| 45 | [太平洋红鲉](https://www.fisheries.noaa.gov/species/pacific-ocean-perch) | [Sebastes alutus](https://www.fishbase.se/summary/Sebastes-alutus.html) | 19 – 32 – 50 | 1.8 | 0.00955 | 3.09 | FishBase 长重估计 |
| 46 | [蓝线方头鱼](https://www.fisheries.noaa.gov/species/blueline-tilefish) | [Caulolatilus microps](https://www.fishbase.se/summary/Caulolatilus-microps.html) | 26 – 51 – 85 | 6.9 | 0.00646 | 3.1 | FishBase 长重估计 |
| 47 | [鲣鱼](https://www.fisheries.noaa.gov/species/pacific-skipjack-tuna) | [Katsuwonus pelamis](https://www.fishbase.se/summary/Katsuwonus-pelamis.html) | 26 – 59 – 99 | 26 | 0.01072 | 3.11 | FishBase 长重估计 |
| 48 | [黑鳍鲨](https://www.fisheries.noaa.gov/species/atlantic-blacktip-shark) | [Carcharhinus limbatus](https://www.fishbase.se/summary/Carcharhinus-limbatus.html) | 80 – 131 – 182 | 62 | 0.00501 | 3.06 | FishBase 长重估计 |
| 49 | [铅灰真鲨](https://www.fisheries.noaa.gov/species/sandbar-shark) | [Carcharhinus plumbeus](https://www.fishbase.se/summary/Carcharhinus-plumbeus.html) | 110 – 177 – 236 | 117 | 0.00479 | 3.07 | FishBase 长重估计 |
| 50 | [大眼金枪鱼](https://www.fisheries.noaa.gov/species/atlantic-bigeye-tuna) | [Thunnus obesus](https://www.fishbase.se/summary/Thunnus-obesus.html) | 64 – 139 – 232 | 205 | 0.01318 | 3.03 | FishBase 长重估计 |
| 51 | [长蛇齿单线鱼](https://www.fisheries.noaa.gov/species/lingcod) | [Ophiodon elongatus](https://www.fishbase.se/summary/Ophiodon-elongatus.html) | 42 – 88 – 151 | 35.6 | 0.00389 | 3.12 | FishBase 长重估计 |
| 52 | [大西洋绵鳚](https://www.fisheries.noaa.gov/species/ocean-pout) | [Zoarces americanus](https://www.fishbase.se/summary/Zoarces-americanus.html) | 37 – 74 – 103 | 5.3 | 0.00186 | 3.2 | FishBase 长重估计 |
| 53 | [大耳马鲛](https://www.fisheries.noaa.gov/species/king-mackerel) | [Scomberomorus cavalla](https://www.fishbase.se/summary/Scomberomorus-cavalla.html) | 39 – 82 – 160 | 44 | 0.00912 | 3.02 | FishBase 长重估计 |
| 54 | [大白鲨](https://www.fisheries.noaa.gov/species/white-shark) | [Carcharodon carcharias](https://www.fishbase.se/summary/Carcharodon-carcharias.html) | 160 – 374 – 547 | 1800 | 0.00871 | 3.05 | FishBase 长重估计 |
| 55 | [巨型蝠鲼](https://www.fisheries.noaa.gov/species/giant-manta-ray) | [Mobula birostris](https://www.fishbase.se/summary/Mobula-birostris.html) | 225 – 415 – 534 | 2200 | 0.01 | 3.04 | FishBase 长重估计 |
| 56 | [远洋白鳍鲨](https://www.fisheries.noaa.gov/species/oceanic-whitetip-shark) | [Carcharhinus longimanus](https://www.fishbase.se/summary/Carcharhinus-longimanus.html) | 97 – 184 – 266 | 165 | 0.00562 | 3.06 | FishBase 长重估计 |
| 57 | [墨西哥湾鲟](https://www.fisheries.noaa.gov/species/gulf-sturgeon) | Acipenser oxyrinchus | 65 – 139 – 255 | 172 | 0.008459682 | 3 | 估算锚点 274.32 cm、174.63 kg |
| 58 | [大西洋狼鱼](https://www.fisheries.noaa.gov/species/atlantic-wolffish) | [Anarhichas lupus](https://www.fishbase.se/summary/Anarhichas-lupus.html) | 37 – 91 – 129 | 23 | 0.00417 | 3.19 | FishBase 长重估计 |
| 59 | [冬鳐](https://www.fisheries.noaa.gov/species/winter-skate) | [Leucoraja ocellata](https://www.fishbase.se/summary/Leucoraja-ocellata.html) | 40 – 82 – 131 | 18.5 | 0.00263 | 3.23 | FishBase 长重估计 |
| 60 | [小须鲸](https://www.fisheries.noaa.gov/species/minke-whale) | Balaenoptera acutorostrata | 540 – 820 – 1030 | 9050 | 0.008 | 3 | 估算锚点 1000 cm、8000 kg |
| 61 | [灰鲸](https://www.fisheries.noaa.gov/species/gray-whale) | Eschrichtius robustus | 930 – 1330 – 1485 | 40800 | 0.012244898 | 3 | 估算锚点 1400 cm、33600 kg |
| 62 | [白鲸](https://www.fisheries.noaa.gov/species/beluga-whale) | Delphinapterus leucas | 290 – 404 – 460 | 1900 | 0.020733884 | 3 | 估算锚点 410 cm、1429 kg |
| 63 | [虎鲸](https://www.fisheries.noaa.gov/species/killer-whale) | Orcinus orca | 435 – 680 – 949 | 9900 | 0.011757812 | 3 | 估算锚点 800 cm、6020 kg |
| 64 | [独角鲸](https://www.fisheries.noaa.gov/species/narwhal) | Monodon monoceros | 427 – 460 – 526 | 1600 | 0.011303155 | 3 | 估算锚点 450 cm、1030 kg |
| 65 | [座头鲸](https://www.fisheries.noaa.gov/species/humpback-whale) | Megaptera novaeangliae | 920 – 1420 – 1750 | 36000 | 0.00708563 | 3 | 估算锚点 1560 cm、26900 kg |
| 66 | [抹香鲸](https://www.fisheries.noaa.gov/species/sperm-whale) | Physeter macrocephalus | 1130 – 1360 – 1580 | 40800 | 0.010358566 | 3 | 估算锚点 1530 cm、37100 kg |
| 67 | [蓝鲸](https://www.fisheries.noaa.gov/species/blue-whale) | Balaenoptera musculus | 1570 – 2430 – 2980 | 149000 | 0.005642242 | 3 | 估算锚点 2650 cm、105000 kg |

各物种名称链接到原始参考资料。实际参数见[尺寸计算代码](../Measurements.cs)，可运行[尺寸和存档检查](../../tests/ports/check.ps1)复核。运行时不联网。
