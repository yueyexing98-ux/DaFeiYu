import {Workbook,SpreadsheetFile,FileBlob} from "@oai/artifact-tool";
import fs from "node:fs/promises";
import assert from "node:assert/strict";
const [out="design/balance",stage="artifacts/balance"]=process.argv.slice(2);
await fs.mkdir(stage,{recursive:true});
const src=(await Promise.all(["Fishery","Fleet","Usage","FleetShop"].map(n=>fs.readFile("src/"+n+".cs","utf8")))).join("\n");
const arr=name=>JSON.parse("["+src.match(new RegExp("\\b"+name+"\\s*=\\s*\\{([^}]+)\\}"))[1]+"]");
const val=name=>Number(src.match(new RegExp("\\b"+name+"\\s*=\\s*(\\d+)"))[1]);
const names=arr("RankNames"),prices=arr("RodCost"),rods=arr("Rods"),limits=arr("AutoMinutes"),fees=arr("AutoUpgradePrice");
const fish=[...src.matchAll(/Tuple.Create\("([^"]+)",(\d),(\d+)\)/g)].map(([,n,r,v],i)=>[n,names[r],+v,i]);
fish.sort((a,b)=>names.indexOf(a[1])-names.indexOf(b[1])||a[2]-b[2]);
assert.equal(fish.length,68);
const rates=["FlexUncommon","FlexRare","Epic","Legendary"].map(arr);
const wb=Workbook.create({defaultFont:"Helvetica Neue"});
const weights=[...src.match(/int\[\]\[\] AutoWeights=\{([^;]+);/)[1].matchAll(/new\[\]\{([^}]+)\}/g)].map(x=>x[1].split(",").map(Number));
assert.equal(weights.length,limits.length);
const [a,b,c,d]=["每碗收益","鱼价表","上钩概率","升级路线"].map(n=>wb.worksheets.add(n));
const R=(s,x)=>s.getRange(x),ink="#193C4C",sea="#116761",mint="#E0F1EC",slate="#486670",sand="#FFF2D9";
const put=(s,x,v)=>{R(s,x).values=[[v]]};
const calc=(s,x,v)=>{R(s,x).formulas=[["="+v]]};
const row=(s,n,vs)=>s.getRangeByIndexes(n-1,1,1,vs.length).write([vs]);
const fmt=(s,x,k="#,##0")=>{let r=R(s,x);r.setNumberFormat(k);r.format.horizontalAlignment="right"};
function base(s,title,last,widths){
 s.showGridLines=false;
 const z=R(s,"A1:"+last+"40");
 z.format.font={name:"Helvetica Neue",size:10,color:ink};z.format.rowHeight=19;z.format.verticalAlignment="center";
 widths.forEach((w,i)=>s.getCell(0,i).format.columnWidth=w);
 put(s,"B2",title);put(s,"B3",s.name);
 R(s,"B2").format.font={name:"Helvetica Neue",size:14,bold:true,color:ink};
 R(s,"B2:"+last+"2").format.borders={bottom:{style:"thin",color:"#A9CEC6"}};
 R(s,"B2").format.rowHeight=29;
 R(s,"B3").format.font.color=sea;
 for(let n of [1,4])R(s,"B"+n).format.rowHeight=8;
}
function bar(s,n,end,title){
 R(s,"A"+n).format.fill="#C2DAD6";
 put(s,"B"+n,title);
 let x=R(s,"B"+n+":"+end+n);
 x.format.fill=mint;x.format.font.bold=true;x.format.font.color=sea;x.format.rowHeight=22;
 R(s,"B"+(n+1)).format.rowHeight=6;
}
function head(s,n,labels){
 row(s,n,labels);
 let r=s.getRangeByIndexes(n-1,1,1,labels.length);
 r.format.fill="#EAF0F2";r.format.font.bold=true;r.format.horizontalAlignment="center";r.format.rowHeight=22;
}
function note(s,n,label){
 put(s,"B"+n,label);R(s,"B"+n).format.font.color=slate;
}
base(a,"大肥鱼的米饭与钓鱼收入","G",[2,22,21,20,20,21,20]);
base(c,"每碗 10 条鱼的抽取规则","I",[2,22,20,20,20,20,20,20,18]);
const rec=b.getRange("A1:D69");
rec.values=[["鱼获名称","稀有度","每条售价（金币）","图鉴编号"],...fish.map(([n,r,p,i])=>[n,r,p,i+1])];
rec.format.font={name:"Helvetica Neue",size:10,color:ink};
rec.format.verticalAlignment="center";rec.format.rowHeight=20;
[30,18,27,18].forEach((w,i)=>b.getCell(0,i).format.columnWidth=w);
const tbl=b.tables.add("A1:D69",true,"FishPrices");tbl.showFilterButton=true;tbl.style="TableStyleLight9";
b.freezePanes.freezeRows(1);
const bh=R(b,"A1:D1");bh.format.fill=sea;bh.format.font.color="#FFFFFF";bh.format.font.bold=true;bh.format.horizontalAlignment="center";bh.format.rowHeight=26;
fmt(b,"C2:D69");
const tones=["#445460","#156354","#2A608A","#75518C","#91501E"];
fish.forEach((f,i)=>{const r=R(b,"A"+(i+2)+":B"+(i+2));r.format.font.color=tones[names.indexOf(f[1])];});
bar(a,5,"G","一碗白米饭");
head(a,7,["Token / 碗","时长（分钟）","鱼获（条）","库存上限（碗）","超过 99 碗","保底周期（碗）"]);
const meal=val("PerMeal");
const minutes=meal*Number(src.match(/const long Period=TimeSpan.TicksPerMinute\*(\d+)/)[1]);
row(a,8,[val("Capacity"),minutes,meal,val("BowlLimit"),"99+",val("PremiumLimit")]);
fmt(a,"B8:E8");fmt(a,"G8");R(a,"F8").format.horizontalAlignment="center";R(a,"B8:G8").format.font.bold=true;
note(a,9,"鱼获先进入鱼筐，售卖后才变成金币。表中按新钓到的鱼计价，体长和体重不影响售价。");
bar(a,11,"G","主竿的售鱼收入（金币）");
head(a,13,["钓竿","从竹竿直购","首碗平均","长期每碗平均","每条平均","每小时平均"]);
for(let j=0;j<6;j++){
 const n=14+j,k=18+j;
 row(a,n,[rods[j],prices[j],"='上钩概率'!G"+k,"='上钩概率'!H"+k,'=IF(OR(E'+n+'="",$D$8<=0),"",E'+n+'/$D$8)','=IF(OR(E'+n+'="",$C$8<=0),"",E'+n+'*60/$C$8)']);
}
fmt(a,"C14:C19");fmt(a,"D14:G19","#,##0.00");
R(a,"E14:E19").format.fill=mint;R(a,"E14:E19").format.font.bold=true;
note(a,20,"首碗按没有保底进度计算。长期均值包含传说保底，假设持续使用同一根主竿，未扣购竿费。逐级补差价见「升级路线」。");
note(a,21,"主竿每碗至少有 1 条稀有或更高品质的鱼。连续 11 碗没有传说，第 12 碗必出传说。");
bar(a,23,"G","自动竿的额外收入（每根，半小时相当于一碗饭的时长）");
head(a,25,["等级","升级费（金币）","分钟 / 条","半小时平均条数","半小时金币","每小时金币"]);
for(let j=0;j<limits.length;j++){
 let n=26+j,col="EFGHI"[j];
 row(a,n,[j+1,j?fees[j-1]:"初始等级",limits[j],'=IF(D'+n+'>0,30/D'+n+',"")','=IF(OR(D'+n+'<=0,COUNT(\'上钩概率\'!D27:D31)<>5),"",E'+n+"*SUMPRODUCT('上钩概率'!D27:D31,'上钩概率'!"+col+"27:"+col+"31))",'=IF(F'+n+'="","",F'+n+'*2)']);
}
fmt(a,"B26:D30");fmt(a,"E26:G30","0.00");
note(a,31,"主竿离开甲板时暂停。自动竿不吃饭，退出程序后停止。半小时平均条数按连续运行计算。");
bar(a,33,"G","船只与自动竿（金币）");
head(a,35,["船型","从木船直购","逐级补差价","自动竿位","新增竿购入价","自动竿全购合计"]);
const boats=arr("hullNames"),auto=arr("AutoRodPrice");
for(let j=0;j<4;j++)row(a,36+j,[boats[j],arr("HullPrice")[j],j?"=C"+(36+j)+"-C"+(35+j):0,j,j?auto[j-1]:0,"=SUM(F$36:F"+(36+j)+")"]);
fmt(a,"C36:G39");
note(a,40,"买更高档船时抵扣已拥有的最高船价，保留旧船。自动竿另购，合计不含升级费。");
note(c,5,"数据来自《大肥鱼干饭记》v18 的米饭、鱼价和上钩配置。同稀有度内，各品种等概率出现。");
head(c,6,["固定普通（条）","固定少见（条）","随机抽取（条）","高品质（条）","保底周期（碗）"]);
const order=src.match(/n.Order=new\[\]\{([^}]+)\}/)[1].split(",").map(Number);
row(c,7,[...[0,1,3,4].map(i=>order.filter(k=>k===i).length),"='每碗收益'!G8"]);
fmt(c,"B7:F7");
head(c,8,["主竿","随机位少见率","随机位稀有率","高品质位史诗率","高品质位传说率","含保底传说率"]);
for(let j=0;j<6;j++){
 const n=9+j;
 row(c,n,[rods[j],...rates.map(r=>r[j]/100),'=IF(OR(COUNT(C'+n+':F'+n+')<>4,MIN(C'+n+':F'+n+')<0,C'+n+'+D'+n+'>1,E'+n+'+F'+n+'>1,$F$7<1),"",IF(F'+n+'=0,1/$F$7,F'+n+'/(1-(1-F'+n+')^$F$7)))']);
}
fmt(c,"C9:G14","0.00%");
R(c,"C9:F14").format.fill=sand;
note(c,15,"随机位其余为普通，高品质位其余为稀有。含保底传说率指每碗高品质位长期抽到传说的概率。");
head(c,17,["钓竿","固定鱼获价值","随机鱼获均值","高品质首碗均值","高品质长期均值","首碗金币","长期每碗金币"]);
for(let j=0;j<6;j++){
 const n=18+j,k=9+j,guard='=IF(OR(G'+k+'="",COUNT($D$27:$D$31)<>5),"",';
 row(c,n,["=B"+k,guard+"$B$7*$D$27+$C$7*$D$28)",guard+"$D$7*((1-SUM(C"+k+":D"+k+"))*$D$27+C"+k+"*$D$28+D"+k+"*$D$29))",guard+"$E$7*((1-SUM(E"+k+":F"+k+"))*$D$29+E"+k+"*$D$30+F"+k+"*$D$31))",guard+"IF(F"+k+"=1,$E$7*$D$31,(E"+k+"*($D$30-$D$29)/(1-F"+k+")+$D$29)*(1-G"+k+")*$E$7+G"+k+"*$D$31*$E$7))",guard+"SUM(C"+n+":E"+n+"))",guard+"SUM(C"+n+":D"+n+")+F"+n+")"]);
}
fmt(c,"C18:H23","0.00");
R(c,"H17").format.columnWidth=20;
R(c,"I1").format.columnWidth=17;
head(c,26,["稀有度","种类数","均价（金币）",...limits.map((_,j)=>"自动竿 "+(j+1)+" 级")]);
names.forEach((name,j)=>{
 const n=j+27,rank="'鱼价表'!$B$2:$B$69",price="'鱼价表'!$C$2:$C$69";
 row(c,n,[name,"=COUNTIF("+rank+",B"+n+")",'=IF(OR(COUNT('+price+')<>68,MIN('+price+')<1,C'+n+'=0),"",AVERAGEIF('+rank+',B'+n+','+price+'))',...weights.map(w=>w[j]/1000)]);
});
fmt(c,"C27:C31");fmt(c,"D27:D31","0.00");fmt(c,"E27:I31","0.0%");
bar(c,33,"H","钓竿商店显示的单条鱼获品质概率（含保底）");
head(c,35,["主竿",...names,"合计"]);
for(let j=0;j<6;j++){
 const k=9+j,n=36+j;
 row(c,n,["=B"+k,"=($B$7+$D$7*(1-C"+k+"-D"+k+"))/'每碗收益'!$D$8","=($C$7+$D$7*C"+k+")/'每碗收益'!$D$8","=1-SUM(C"+n+":D"+n+",F"+n+":G"+n+")","=IF(F"+k+"=1,0,$E$7*E"+k+"*(1-G"+k+")/(1-F"+k+")/'每碗收益'!$D$8)","=$E$7*G"+k+"/'每碗收益'!$D$8","=SUM(C"+n+":G"+n+")"]);
}
fmt(c,"C36:H41","0.0%");
base(d,"钓竿升级与换船时间","G",[2,32,21,20,20,20,20]);
bar(d,5,"G","主竿升级（金币）");
head(d,7,["目标钓竿","从竹竿直购","逐级补差价","每碗多赚","补差回本（碗）","累计耗时（小时）"]);
for(let j=1;j<=5;j++){
 const k=j+14,n=j+7,main="'每碗收益'!";
 row(d,n,[rods[j],"="+main+"C"+k,"=C"+n+"-"+main+"C"+(k-1),"="+main+"E"+k+"-"+main+"E"+(k-1),'=IF(E'+n+'>0,D'+n+'/E'+n+',"")','=IFERROR('+(j>1?"G"+(n-1)+"+":"")+"D"+n+"/"+main+"G"+(k-1)+',"")']);
}
fmt(d,"C8:D12");fmt(d,"E8:G12","0.00");
note(d,13,"按长期平均收入估算累计用时。买更高档的竿只补与已拥有最高档之间的差价，旧竿保留。");
bar(d,15,"G","四根中间竿的 16 种买法（小时）");
head(d,17,["买过的中间竿","平均用时","较直攒省时","用时第 10 百分位","用时第 90 百分位","平均消耗碗数"]);
const sim=await fs.readFile("reviews/18-fleet/routes.txt","utf8");
const plans=[...sim.matchAll(/main ([01]+) average=([\d.]+)h p10=([\d.]+)h p90=([\d.]+)h/g)];
assert.equal(plans.length,16);
plans.sort((a,b)=>+a[2]-b[2]);
plans.forEach(([,bits,h,lo,hi],j)=>{
 const mask=parseInt(bits,2),n=18+j;
 const path=rods.slice(1,5).filter((_,k)=>mask&(1<<k)).map(r=>r.slice(0,1)).join(" → ");
 row(d,n,[path||"竹竿直攒",+h,"=$C$33-C"+n,+lo,+hi,"=C"+n+"*60/'每碗收益'!$C$8"]);
});
fmt(d,"C18:G33","0.00");
R(d,"B18:G18").format.fill=mint;R(d,"B33:G33").format.fill=sand;
note(d,34,"模拟每种路线 10,000 次。每碗卖完再买竿，保留余额和保底进度，不计自动竿和其他消费。");
note(d,35,"模拟结果对应发布时的数值，调整其他页的参数不会重跑模拟。百分位列之间包含约八成结果。");
bar(d,37,"G","自动竿升级与下一根竿（小时）");
head(d,39,["升到的等级","本次费用","每小时多赚","回本用时","攒到第 2 根","攒到第 3 根"]);
const times=[...sim.matchAll(/auto (\d) level (\d) to afford auto \d: ([\d.]+)h/g)].map(x=>+x[3]);
assert.equal(times.length,10);
for(let j=0;j<5;j++){
 const k=26+j,n=40+j;
 row(d,n,[j+1,j?"='每碗收益'!C"+k:"初始等级",j?"='每碗收益'!G"+k+"-'每碗收益'!G"+(k-1):"—",j?'=IF(D'+n+'>0,C'+n+'/D'+n+',"")':"—",times[j],times[j+5]]);
}
fmt(d,"B40:C44");fmt(d,"D40:G44","0.00");R(d,"B44:G44").format.fill=mint;
note(d,45,"从零余额开始，已有空位和一根新竿。只用自动竿所得，够钱即升级至指定等级，再攒下一根。");
note(d,46,"攒第 3 根时第 1 根已满级。两列均为每条路线 10,000 次模拟的平均在线时长，不含购船时间。");
for(let n=41;n<=46;n++){R(d,"B"+n+":G"+n).format.rowHeight=19;R(d,"B"+n+":G"+n).format.font={name:"Helvetica Neue",size:10,color:ink};}

const runs=[...sim.matchAll(/voyage (\w+) bowls=(\d+) hours=(\d+) medians=([\d,]+) p10=(\d+) p90=(\d+) avg=([\d.]+)/g)];
assert.equal(runs.length,9);
const labels={"12Sa345YbC":"逐级换船，双自动竿","12Sa345C":"小艇，一根自动竿","12345C":"只升级主竿","12345SaYbC":"钻石竿后再买小艇","C":"竹竿直攒游轮"};
R(d,"A47:G62").format.font={name:"Helvetica Neue",size:10,color:ink};
R(d,"A47:G62").format.rowHeight=19;
R(d,"A47:G62").format.verticalAlignment="center";
bar(d,48,"G","从木船到豪华游轮（天）");
head(d,50,["购船路线","每天碗数","每天在线（小时）","第 10 百分位","中位天数","第 90 百分位"]);
runs.forEach(([,plan,bowls,hours,median,p10,p90],j)=>{
 assert(labels[plan]);
 row(d,51+j,[labels[plan],+bowls,+hours,+p10,+median.split(",")[5],+p90]);
});
fmt(d,"C51:G59");R(d,"B51:G51").format.fill=mint;
note(d,60,"每条路线模拟 10,000 次，每半小时卖清鱼筐。在线时间包含主竿钓鱼时间。结果按当前版本固定。");
note(d,61,"逐级换船路线先买铁竿，再买小艇并升满首根自动竿，接着升到钻石竿，买游艇并升满第二根自动竿。");
note(d,62,"每天钓三碗、在线四小时的模拟中，小艇和游艇的购买中位数分别为第 "+runs[0][4].split(",")[0]+" 天和第 "+runs[0][4].split(",")[3]+" 天。");
wb.recalculate();
const problems=await wb.inspect({kind:"match",searchTerm:"#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!",options:{useRegex:true,maxResults:100}});
console.log(problems.ndjson.slice(0,240));
console.log((await wb.inspect({kind:"table",range:"每碗收益!B13:G19",include:"values,formulas",tableMaxRows:7,tableMaxCols:6,maxChars:450})).ndjson);
await fs.mkdir(out,{recursive:true});
const file=stage+"/大肥鱼钓鱼数值表.xlsx";
await (await SpreadsheetFile.exportXlsx(wb)).save(file);
for(const [s,range,i] of [[a,"A1:G40",0],[b,"A1:D17",1],[c,"A1:I41",2],[d,"A1:G62",3]]){
 const png=await wb.render({sheetName:s.name,range,scale:1,format:"png"});
 await fs.writeFile(stage+"/preview"+i+".png",new Uint8Array(await png.arrayBuffer()));
}
const saved=await SpreadsheetFile.importXlsx(await FileBlob.load(file));
const [sa,sb,sc]=[0,1,2].map(i=>saved.worksheets.getItemAt(i));
assert.deepEqual(R(sb,"A2:D69").values,rec.values.slice(1));
assert.equal(sb.tables.items.length,1);
const mean=names.map(r=>{const p=fish.filter(f=>f[1]===r);return p.reduce((sum,f)=>sum+f[2],0)/p.length});
const earnings=()=>R(sa,"E14:E19").values.flat();
console.log("Expected gold",JSON.stringify(earnings()),"Auto",JSON.stringify(R(sa,"F26:F30").values));
for(let j=0;j<6;j++){
 const [u,r,e,l]=rates.map(k=>k[j]/100);
 const legend=l/(1-(1-l)**val("PremiumLimit")),epic=e*(1-legend)/(1-l);
 const want=[9*(1-u-r),9*u,9*r+1-epic-legend,epic,legend].reduce((v,x,i)=>v+x*mean[i],0);
 assert(Math.abs(earnings()[j]-want)<1e-6,"rod "+j+" vs "+want);
}
for(let j=0;j<5;j++){
 const want=weights[j].reduce((v,x,i)=>v+x*mean[i],0)*30/1000/limits[j];
 assert(Math.abs(R(sa,"F"+(26+j)).values[0][0]-want)<1e-6,"auto "+j+" vs "+want);
}
const timesheet=saved.worksheets.getItemAt(3);
const calculated=prices.slice(1).reduce((sum,p,i)=>sum+(p-prices[i])/(2*earnings()[i]),0);
assert(Math.abs(R(timesheet,"G12").values[0][0]-calculated)<.00001);
for(let j=0;j<6;j++){
 const odds=R(sc,"C"+(j+36)+":G"+(j+36)).values.flat();
 assert(Math.abs(odds.reduce((v,x,i)=>v+x*mean[i],0)*meal-earnings()[j])<1e-5,"odds vs expected "+j);
}
const hulls=arr("HullPrice");
assert.deepEqual(R(sa,"C36:C39").values.flat(),hulls);
assert.deepEqual(R(sa,"D36:D39").values.flat(),hulls.map((h,j)=>j?h-hulls[j-1]:0));
assert.equal(R(sa,"G39").values[0][0],auto.reduce((a,b)=>a+b,0));
assert.equal(R(timesheet,"F51").values[0][0],+runs[0][4].split(",")[5]);
put(sa,"C38",hulls[2]+10);saved.recalculate();
assert.equal(R(sa,"D39").values[0][0],hulls[3]-hulls[2]-10);
put(sa,"C38",hulls[2]);saved.recalculate();
const ref=earnings()[0];
for(const v of [5,null,-1,1]){
 put(sb,"C2",v);saved.recalculate();const got=earnings()[0];console.log("C2",v,"E14",got);
 assert(v===5?got>ref:v===1?Math.abs(got-ref)<1e-6:!got);
}
await fs.copyFile(file,out+"/大肥鱼钓鱼数值表.xlsx");
// A single-screen price card, sorted in columns with the same five grade
// colors as the in-game guide. The Excel inventory remains filterable.
const cardBook=Workbook.create({defaultFont:"Microsoft YaHei"});
const card=cardBook.worksheets.add("鱼价速查");
card.showGridLines=false;
const box=R(card,"A1:Q21");
box.format.font={name:"Microsoft YaHei",size:11,color:ink};
box.format.rowHeight=23;box.format.verticalAlignment="center";
box.format.fill="#FFFBF2";
for(let i=0;i<17;i++)card.getCell(0,i).format.columnWidth=[1.8,19,7.7,7.7][i%4];
put(card,"B2","大肥鱼干饭记   /   鱼价速查");
R(card,"B2").format.font={name:"Microsoft YaHei",size:15,bold:true,color:ink};
put(card,"J2","新钓鱼获的单条售价，单位为金币");
R(card,"J2").format.font.color=sea;
for(let i=0;i<4;i++){
 const x=1+i*4,r=card.getRangeByIndexes(2,x,1,3);
 r.values=[["鱼获","品质","金币"]];r.format.fill=mint;r.format.font.bold=true;
 r.format.font.color=sea;r.format.horizontalAlignment="center";
 const group=fish.slice(i*17,(i+1)*17);
 card.getRangeByIndexes(3,x,17,3).values=group.map(a=>a.slice(0,3));
 card.getRangeByIndexes(3,x+1,17,2).format.horizontalAlignment="center";
 for(let k=0;k<17;k++){
  const part=card.getRangeByIndexes(3+k,x,1,3);
  if(k%2==0)part.format.fill="#F2F5F1";
  part.format.font.color=tones[names.indexOf(group[k][1])];
  card.getCell(3+k,x+2).format.font.bold=true;
 }
}
const sheet=await cardBook.render({sheetName:card.name,range:"A1:Q21",scale:1.05,format:"png",headers:false});
await fs.writeFile(stage+"/fish-prices.png",new Uint8Array(await sheet.arrayBuffer()));
console.log("verified");
