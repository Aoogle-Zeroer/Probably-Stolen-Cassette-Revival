using PowerOfMusic;
using System.Reflection;
int count=0;
void Check(bool ok,string test){
    if(!ok) throw new Exception(test);
    count++;
}
bool MusicRow((string title,List<ItemFeature> features) row,int percent){
    if(row.title!="power_of_music_title" || row.features.Count!=1) return false;
    var f=row.features[0];
    return f.label=="power_of_music_tape" && f.actual==f.label && !f.isExposable &&
        f.stage==ItemFeature.ValueStage.Final && f.mod==percent && f.modifier==percent;
}
var entry=new ModEntry();
entry.Init(new());
var patch=typeof(ModEntry).GetNestedType("CreatePlayer",BindingFlags.NonPublic)
    .GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic);
var player=new GameItem{contentWindow=new()};
var row=(MachineryPanelRow)player.contentWindow.childElement;
var originals=row.Panels.ToArray();
patch.Invoke(null,[player]);
Check(row.Panels.Count==4,"disabled");
entry.OnEnable();
entry.OnEnable();
patch.Invoke(null,[player]);
patch.Invoke(null,[player]);
Check(row.Panels.Count==6 && row.columns==0,"one row, no duplicates");
Check(originals.SequenceEqual(row.Panels.Take(4)),"original panel order");
Check(row.children.Count==4 && row.GetStorage(1)==originals[1].storage,"deck unchanged");
var tape=(GameSlotInventory)row.GetStorage(2);
var cell=(GameSlotInventory)row.GetStorage(3);
Check(tape.width==2 && tape.height==2 && cell.width==1 && cell.height==2,"dimensions");
GameItem Item(string id,string tag)=>new(){identifier=id,tags={"IS_OWNED_TAG",tag}};
foreach(var suffix in new[]{"","l","d"})
    for(int i=1;i<=14;i++){
        var item=Item("cassette"+i+suffix,"CASSETTE_TAG");
        Check(tape.Allows(item) && !cell.Allows(item),"tape "+item.identifier);
        var tooltip=new RichTextBuilder();
        item.tags.Remove("IS_OWNED_TAG");
        ModHook.OnCreateTooltipLate(tooltip,item);
        int cost=i switch { 3 or 11=>10, 2 or 4 or 6 or 7 or 10 or 14=>3, _=>6 };
        Check(tooltip.lines.SequenceEqual(new[]{"power_of_music_preview","power_of_music_"+item.identifier,"power_of_music_cost_"+cost,"power_of_music_cooldown_"+Selection.Cooldown(item.identifier)}),"preview "+item.identifier);
    }
foreach(var suffix in new[]{"","_ext","_dis","_breeder"}){
    var item=Item("energy_credit"+suffix,"power_source_item");
    Check(cell.Allows(item) && !tape.Allows(item),"cell "+item.identifier);
}
var bad=Item("cassette1","CASSETTE_TAG");
bad.tags.Add("MOD_ID_TAG");
Check(!tape.Allows(bad),"foreign");
var other=new RichTextBuilder();
ModHook.OnCreateTooltipLate(other,bad);
ModHook.OnCreateTooltipLate(other,Item("energy_credit","power_source_item"));
Check(other.lines.Count==0,"no unrelated tooltips");
bad.tags.Clear();
bad.tags.Add("CASSETTE_TAG");
Check(!tape.Allows(bad),"unowned");
Check(!cell.Allows(Item("energy_credit_hyp","power_source_item")),"unsupported cell");
Check(!tape.Allows(Item("cassette1","power_source_item")),"wrong tag");
var second=new MachineryPanelRow();
ModEntry.Attach(second);
Check(second.GetStorage(2)!=tape && second.GetStorage(3)!=cell,"independent slots");
PlayerStore.Instance=new();
EmporiumEntry.Instance=new(){cassettePlayer=player};
var store=PlayerStore.Instance;
void Open(int day){
    StoreStation.Instance.dayCounter=day;
    store.storeState=PlayerStore.StoreState.OPEN;
    ModHook.OnShutterOpenedEarly();
}
void Close(){
    ModHook.OnShutterClosedEarly();
    store.storeState=PlayerStore.StoreState.CLOSED;
}
string[] expected={"012","000","222","001","111","012","001","001","012","000","012","002","001","012"};
for(int n=1;n<=14;n++){
    int grade=0;
    foreach(string suffix in new[]{"d","l",""})
        Check(Selection.Cooldown("cassette"+n+suffix)==expected[n-1][grade++]-'0',"interval "+n+suffix);
}
GameItem Tape(string code)=>Item("cassette"+code,"CASSETTE_TAG");
var battery=cell.childItem=Item("energy_credit","power_source_item");
var original=tape.childItem=Tape("11l");
original.uniqueId=111;
string Status(){
    var text=new RichTextBuilder();
    ModHook.OnCreateTooltipLate(text,tape.childItem);
    return text.lines.Last();
}
battery.energy=10;
StoreStation.Instance.dayCounter=15;
Check(Status()=="power_of_music_reserved","morning reservation");
store.IsLoadingSave=true;
Open(15);
Check(!tape.locked && battery.energy==10 && ModHelper.data.Count==0,"loading guard");
store.IsLoadingSave=false;
battery.energy=9;
Check(Status()=="power_of_music_low","low charge status");
Open(15);
Check(battery.energy==9 && !tape.locked,"no partial drain");
battery.energy=10;
Open(15);
Check(battery.energy==10 && !tape.locked,"no late retry");
Close();
Open(16);
Check(battery.energy==0 && tape.locked && !cell.locked && tape.maxSlotRemoveItemFunc(original,tape,null)==0,"exact charge and tape only");
cell.childItem=null;
Check(Status()=="power_of_music_active","active after battery removal");
ModHook.OnGameLoadedInit();
Check(!tape.locked,"reset");
ModHook.OnGameLoadedLate();
Check(tape.locked,"restore even without cell");
cell.childItem=battery;
battery.energy=60;
Open(16);
Check(battery.energy==60,"no second charge");
var saved=ModHelper.data;
ModHook.OnGameLoadedInit();
ModHelper.data=new();
ModHook.OnGameLoadedLate();
Check(!tape.locked,"independent save");
ModHelper.data=saved;
tape.childItem=Tape("11l");
ModHook.OnGameLoadedLate();
Check(!tape.locked,"same type different identity");
tape.childItem=original;
ModHook.OnGameLoadedLate();
Close();
Check(!tape.locked && tape.maxSlotRemoveItemFunc(original,tape,null)>0,"unlocked at closing");
var tip=new RichTextBuilder();
ModHook.OnCreateTooltipLate(tip,original);
Check(tip.lines.Contains("power_of_music_night"),"night eligibility");
tape.childItem=Tape("11d");
Check(Status()=="power_of_music_cooling","same track wait status");
Open(17);
Check(!tape.locked && battery.energy==60,"shared cooldown");
Close();
Open(18);
Check(tape.locked && battery.energy==50,"replay after gap");
Close();
Open(19);
Check(tape.locked && battery.energy==40,"automatic zero gap repeat");
Close();
tape.childItem=Tape("10");
Open(20);
Check(!tape.locked && battery.energy==40,"no supply");
Close();
Open(21);
Check(tape.locked && battery.energy==37,"supply day");
Close();
for(int i=1;i<=14;i++) CassetteHelper.owned.Add("cassette"+i);
Open(28);
Check(!tape.locked && battery.energy==37,"collection complete");
Close();
tape.childItem=Tape("12d");
Open(29);
Check(!tape.locked && battery.energy==37,"no confirmed customer");
Close();
tape.childItem=Tape("3");
Open(30);
Close();
tape.childItem=Tape("3d");
Open(32);
Check(!tape.locked && battery.energy==27,"two-day gap");
Close();
Open(33);
Check(tape.locked && battery.energy==17,"two-day gap completed");
Close();
cell.childItem=null;
tape.childItem=Tape("2");
Check(Status()=="power_of_music_missing","missing battery status");
Open(34);
Check(!tape.locked,"missing battery");
Close();
cell.childItem=battery;
Open(35);
Check(tape.locked && battery.energy==14,"resume on later day");
Close();
CassetteHelper.owned.Clear();
var counter=EmporiumEntry.Instance.backInvinvElement;
long Price(GameItem item){
    long value=100;
    Trade.Quote.Postfix(item,ref value);
    return value;
}
for(int n=1;n<=14;n++) for(int grade=0;grade<3;grade++){
    int Pick(int d,int l,int p)=>new[]{d,l,p}[grade];
    string suffix=new[]{"d","l",""}[grade];
    string code=n+suffix;
    ModHelper.data.Clear();
    battery.energy=100;
    tape.childItem=Tape(code);
    StoreStation.Instance.dayCounter=70;
    store.storeState=PlayerStore.StoreState.MORNING;
    var client=store.currentClientInstance=new(){identifier="plain"};
    var manager=store.storeClientManager=new();
    var originalClient=new StoreClient{identifier="mita",spriteName="hat_mita:customer"};
    manager.AddClient(originalClient);
    store.types=[new("base",500),new("A",400),new("A",300),new("B",100),new("C",0)];
    Showcase.Begin.Prefix(store);
    Showcase.Extra.Postfix(manager);
    Showcase.Extra.Postfix(manager);
    Showcase.Normal.Prefix(manager);
    List<(string,int,string)> forecast=[("other",75,"other"),("food",75,"sign_food"),("water",75,"sign_water")];
    Showcase.Prediction.Postfix(forecast);
    Check(forecast[0].Item2==75 && forecast[1].Item2==(code=="12d"?100:75) && forecast[2].Item2==75,"prediction "+code);
    if(code=="12d"){
        var seller=new StoreClient{attractedItemId="sign_food"};
        manager.AddClient(seller);
        Showcase.Enqueued.Postfix(manager,seller);
    }
    Showcase.Normal.Finalizer();
    Check(manager.clientStack[0]==originalClient && manager.clientStack.Count==1+(n==12?Pick(1,1,2):0),"queue "+code);
    Open(70);
    ModHook.OnShutterOpenedLate();
    Open(70);
    Check(Workshop.Grade(n)==grade && battery.energy==100-Selection.TapeCosts["cassette"+code],"activated "+code);
    var goods=new GameItem{identifier="goods",parentInventory=counter};
    var sale=Item("cassette1","JUNK");
    sale.parentInventory=counter;
    sale.tags.Add("LUXURY_ITEM");
    counter.childItems=[goods,new(){identifier="b"},new(){identifier="c"}];
    int value=4;
    switch(n){
        case 1:
            Check(!Effects.Bargain.Stay(originalClient),"Mita leaves unchanged");
            for(int j=0;j<4;j++) Check(Effects.Bargain.Stay(client)==(j<Pick(1,2,4)),"stay "+code);
            break;
        case 2:
            Trade.BuyMany.Prefix(counter.childItems);
            Check(Price(goods)==Pick(75,80,85),"first order");
            Trade.Bought.Postfix(sale,50);
            Trade.Bought.Postfix(sale,50);
            Check(Price(goods)==Pick(75,80,85),"frozen order");
            Trade.BuyMany.Finalizer();
            Check(Workshop.Uses("purchase")==1 && Price(goods)==Pick(100,85,85),"second order");
            Workshop.Count("purchase");
            Check(Price(goods)==Pick(100,100,85),"third order");
            Workshop.Count("purchase");
            Check(Price(goods)==100,"exhausted");
            break;
        case 3: Check(Price(goods)==Pick(80,85,88) && Price(sale)==Pick(85,95,99),"two-sided"); break;
        case 4:
            Check(Price(sale)==Pick(125,135,145),"junk");
            Workshop.Count("sale");
            Check(Price(sale)==Pick(125,135,125),"next junk");
            sale.tags.Remove("JUNK");sale.tags.Add("BASIC_MATERIAL");
            Check(Price(sale)==Pick(110,100,100),"materials");break;
        case 5:
            var hat=new StoreClient{identifier="expeditionSupplier",spriteName="hat_mita:customer",
                sourceModId="mita_collection",clientIntent=StoreClient.ClientIntent.SELLNBUY,useClientBudget=true};
            var food=Item("small_raw_meat","FOOD");
            food.price=91;
            food.parentInventory=counter;
            store.currentClientInstance=hat;
            Check(food.GetNegociatedValue()==91 && Workshop.Uses("buyers")==0,"arrival alone does not count");
            for(int j=1;j<=4;j++){
                Trade.NextBuyer.Prefix();
                store.currentClientInstance=j==2?hat:client;
                var soldItem=j==2?food:sale;
                long expectedPrice=j==1?100:j==2?Pick(113,107,102):j==3?Pick(100,118,112):Pick(100,100,112);
                Check(soldItem.GetNegociatedValue()==expectedPrice,"buyer "+j+" "+code);
                if(j==2){
                    var rows=new List<(string,List<ItemFeature>)>{("Mita",[new()])};
                    Trade.Detail.Postfix(food,ItemFeature.ValueStage.Final,rows);
                    Check(rows.Count==2 && MusicRow(rows[1],Pick(24,18,12)),"hat price row");
                    Check(Price(sale)==100 && Price(goods)==100,"hat special trade excluded");
                    hat.clientIntent=StoreClient.ClientIntent.BUY;
                    Check(food.GetNegociatedValue()==expectedPrice,"food buyer without barter");
                    hat.clientIntent=StoreClient.ClientIntent.SELLNBUY;
                    food.tags.Add("MOD_ID_TAG");
                    Check(food.GetNegociatedValue()==91,"hat mod item excluded");
                    food.tags.Remove("MOD_ID_TAG");
                }
                for(int repeat=0;repeat<2;repeat++){
                    Trade.Sold.Prefix(soldItem,out var valid);
                    soldItem.tags.Remove("IS_OWNED_TAG");
                    Trade.Sold.Postfix(soldItem,valid);
                    soldItem.tags.Add("IS_OWNED_TAG");
                    Check(soldItem.GetNegociatedValue()==expectedPrice && Workshop.Uses("buyers")==j,"same buyer");
                }
            }
            break;
        case 7:
            var feature=new ItemFeature();
            Effects.Confront.Prefix(new(){identifier="dsp_items_hat_mita_doll"});
            Effects.Inspection.Postfix(feature);
            Check(feature.mod==0 && Workshop.Uses("correct")==0,"ignore Mita item");
            Effects.Confront.Finalizer();
            Effects.Confront.Prefix(goods);
            Effects.Inspection.Postfix(feature);
            Check(feature.mod==Pick(-25,-30,-40),"correct");
            Effects.Inspection.Postfix(feature);
            Check(feature.mod==Pick(-25,-30,-25),"repeat correct");
            Effects.Confront.Finalizer();
            StoreReputation.rep=0;
            for(int j=0;j<2;j++) Effects.Mistake.Penalty("test",-2,true);
            Check(StoreReputation.rep==Pick(-2,-4,-4),"penalty");break;
        case 8:
            Check(Price(goods)==Pick(88,100,100),"ordinary bulk");
            Trade.BuyOne.Prefix();
            Check(Price(goods)==100,"single purchase");
            Trade.BuyOne.Finalizer();
            counter.childItems[2].identifier="b";
            Check(Price(goods)==100,"distinct");
            Trade.Wholesale.Prefix();
            value=100;
            Trade.WholesalePrice.Prefix();
            Trade.WholesalePrice.Postfix(ref value);
            Trade.WholesalePrice.Finalizer();
            int cost=100;
            Trade.Bought.Prefix(ref cost);
            Check(value==Pick(100,80,75) && cost==value,"wholesale");
            Trade.Bought.Postfix(sale,cost);
            Trade.Wholesale.Finalizer();
            value=100;
            Trade.WholesalePrice.Postfix(ref value);
            Check(value==Pick(100,80,85),"subsequent wholesale");break;
        case 9:
            Check(Price(goods)==Pick(94,91,90) && Price(sale)==Pick(104,100,100),"music");
            if(grade==0){
                var meat=Item("small_raw_meat","FOOD");
                meat.parentInventory=counter;
                meat.price=(long)Math.Round(65*(1+(15+15)/100.0));
                Check(meat.price==84 && meat.GetNegociatedValue()==87,"65 plus two market bonuses and music");
                var sections=new List<(string,List<ItemFeature>)>{("market",[new(),new()])};
                Trade.Detail.Postfix(meat,ItemFeature.ValueStage.Market,sections);
                Check(sections.Count==1,"no duplicate on market stage");
                Trade.Detail.Postfix(meat,ItemFeature.ValueStage.Final,sections);
                Check(sections.Count==2 && MusicRow(sections[1],4),"music breakdown");
                Check(meat.GetNegociatedValue()==87 && sections[0].Item2.Count==2,"display does not stack");
                Trade.Detail.Postfix(goods,ItemFeature.ValueStage.Final,sections);
                Check(MusicRow(sections[2],-6),"purchase breakdown");
                store.currentClientInstance=originalClient;
                Trade.Detail.Postfix(meat,ItemFeature.ValueStage.Final,sections);
                Check(sections.Count==3,"no Mita breakdown");
                store.currentClientInstance=client;
                Trade.Sold.Prefix(sale,out var sold);
                sale.tags.Remove("IS_OWNED_TAG");
                Trade.Sold.Postfix(sale,sold);
                Check(Price(sale)==100,"no repeat discount");
            }
            break;
        case 10:
            Effects.Supply.Prefix();
            string stock="cassette1d";
            Effects.Restock.Prefix(ref stock);
            Check(stock=="cassette14"+suffix,"supplier "+code);
            Effects.Supply.Finalizer();break;
        case 13:
            Check(Price(sale)==Pick(130,120,130),"luxury");
            Workshop.Count("sale");
            Check(Price(sale)==Pick(130,120,110),"next luxury");break;
    }
    store.currentClientInstance=originalClient;
    foreach(string skin in new[]{"hat_mita","crazy_mita","sleepy_mita","short_hair_mita","mila"}){
        originalClient.spriteName=skin+":customer";
        Check(Price(goods)==100 && Price(sale)==100,"Mita trade "+skin+code);
    }
    store.currentClientInstance=new(){sourceModId="mita_collection"};
    Check(Price(goods)==100 && Price(sale)==100,"Mod source "+code);
    store.currentClientInstance=client;
    goods.tags.Add("MOD_ID_TAG");
    Check(Price(goods)==100,"mod item "+code);
    Close();
    Check(Workshop.Grade(n)<0,"closed "+code);
    var machine=new GameItem{identifier="printer"};
    if(n==12) Check(Workshop.Number("joined")==Pick(1,1,2),"confirmed count");
    if(n==6){
        Effects.Arrive.Prefix();
        Effects.Scavenge.Postfix(ref value);
        Check(value==6+grade,"extra attempts");
        Effects.Depart.Postfix();
        Effects.Arrive.Prefix();
        value=4;
        Effects.Scavenge.Postfix(ref value);
        Check(value==4,"second visit");
    }
    if(n==11){
        for(int j=0;j<2;j++){
            Effects.Progress.Prefix(machine,out int before);
            machine.energy+=4;
            Effects.Progress.Postfix(machine,before);
            Check(machine.energy==6+grade+4*j,"progress");
        }
    }
    if(n==14){
        Effects.Recycle.Postfix(machine,ref value);
        Check(value==6+grade,"recycle");
    }
}
foreach(string reason in new[]{"blocked","removed","low","empty","cooling","unattractive"}){
    ModHelper.data.Clear();
    battery.energy=reason=="low"?5:6;
    tape.childItem=Tape("12");
    store.storeState=PlayerStore.StoreState.MORNING;
    store.attractiveness=reason=="unattractive"?99:100;
    if(reason=="cooling") Workshop.Put("next12",71);
    store.types=reason=="empty"?[]:[new("base",500),new("A",400)];
    var manager=store.storeClientManager=new(){reject=reason=="blocked"};
    Showcase.Begin.Prefix(store);
    Showcase.Extra.Postfix(manager);
    if(reason=="removed"){ Check(manager.clientStack.Count==1,"before removal");manager.clientStack.Clear(); }
    Open(70);
    Check(manager.clientStack.Count==0 && !tape.locked && Workshop.Number("paid")==-1 &&
        Workshop.Number("next12")== (reason=="cooling"?71:-1) && battery.energy==(reason=="low"?5:6),"T12 "+reason);
    Close();
}

foreach(string reason in new[]{"no space","rejected","other sign","Mita","low"}){
    ModHelper.data.Clear();
    store.storeState=PlayerStore.StoreState.MORNING;
    store.attractiveness=200;
    tape.childItem=Tape("12d");
    battery.energy=reason=="low"?5:6;
    var manager=store.storeClientManager=new(){reject=reason=="rejected"};
    List<(string,int,string)> signs=[("seller",75,"sign_medical")];
    Showcase.Begin.Prefix(store);
    Showcase.Prediction.Postfix(signs);
    Check(signs[0].Item2==75,"forecast stays vanilla");
    Showcase.Normal.Prefix(manager);
    Showcase.Prediction.Postfix(signs);
    Check(signs[0].Item2==(reason=="low"?75:100),"eligible roll");
    if(reason!="no space"){
        var visitor=new StoreClient{attractedItemId=reason=="other sign"?"sign_water":"sign_medical",
            spriteName=reason=="Mita"?"hat_mita:customer":"seller"};
        manager.AddClient(visitor);
        Showcase.Enqueued.Postfix(manager,visitor);
    }
    Showcase.Normal.Finalizer();
    Open(70);
    Check(!tape.locked && Workshop.Number("next12")==-1 && battery.energy==(reason=="low"?5:6),"T12d "+reason);
    if(reason!="low"){
        var signTip=new RichTextBuilder();
        ModHook.OnCreateTooltipLate(signTip,tape.childItem);
        Check(signTip.lines.Contains("power_of_music_no_customer"),"missing customer signTip");
    }
    Close();
}

entry.OnDisable();
Check(!tape.locked && ModHook.OnShutterOpenedEarly==null && ModHook.OnGameLoadedLate==null,"release on disable");
Check(ModHook.OnCreateTooltipLate==null,"tooltip unsubscribed");
Check(row.GetStorage(2)==tape,"never detach in-use slot");
Console.WriteLine($"{count} offline assertions passed");
