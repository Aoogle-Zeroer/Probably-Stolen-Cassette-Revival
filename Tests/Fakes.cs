public interface IMod {}
public static class ModHook { public static Action OnGameLoadedInit,OnGameLoadedLate,OnShutterOpenedLate,OnShutterOpenedEarly,OnShutterClosedEarly; public static Action<RichTextBuilder,GameItem> OnCreateTooltipLate; }
public class RichTextBuilder {
    public List<string> lines=new();
    public void AddLine(string text,bool bold=false)=>lines.Add(text);
}
public class ModManifest {}
public static class ModHelper {
    public static Dictionary<string,string> data=new();
    public static string GetModData(string id,string key,string fallback)=>data.GetValueOrDefault(id+":"+key,fallback);
    public static void SetModData(string id,string key,string value)=>data[id+":"+key]=value;
 public static string GetLocalized(string id,string key)=>key; }
public static class MachineCassettePlayer { public static GameItem CassettePlayer()=>new(); }
public class PixelWindow { public object childElement=new MachineryPanelRow(); }
public class GameItem {
    public PixelWindow contentWindow;
    public GameInventory parentInventory;
    public bool IsGameItemType(string type)=>tags.Contains(type);
    public long price=100;
    public long GetNegociatedValue(){
        long result=price;
        PowerOfMusic.Trade.Quote.Postfix(this,ref result);
        return result;
    }
    public int GetInt()=>energy;
    public void SetInt(int value)=>energy=value;
    public void ModifyTag(string key,Action<GameItem> f)=>f(this);
    public string identifier;
    public int uniqueId,energy;
    public int GetUniqueID()=>uniqueId==0 ? uniqueId=100 : uniqueId;
    public int ReadTagInt(string key)=>energy;
    public void Validate(){}
    public HashSet<string> tags=new();
    public bool IsTag(string tag)=>tags.Contains(tag);
}
public static class GeneralHelper { public static bool IsItemOwned(GameItem i)=>i.IsTag("IS_OWNED_TAG"); }
public class GameInventory {
    public List<GameItem> childItems=new();
    public bool locked;
    public void LockInv()=>locked=true;
    public void UnlockInv()=>locked=false;
    public bool IsRemoveLocked()=>locked;
}
public class GameGridInventory : GameInventory {}
public class GameSlotInventory(int w,int h) : GameInventory {
    public int width=w,height=h;
    public GameItem childItem;
    public Func<GameItem,GameInventory,object,int> maxSlotRemoveItemFunc;
    public Func<GameItem,GameInventory,bool> mayInventoryAddItemFunc;
    public void SetBackgroundFadeSprite(string atlas,string sprite){}
    public bool Allows(GameItem item)=>mayInventoryAddItemFunc(item,this);
}
public record MachineryPanel(string role,GameInventory storage=null);
public static class MachineHelper {
    public static MachineryPanel Panel(string label,GameSlotInventory slot,string role)=>new(role,slot);
}
public class MachineryPanelRow {
    public int columns=3;
    public List<MachineryPanel> Panels=[new("storage",new GameGridInventory()),new("cassette",new GameGridInventory()),new("controls"),new("volume")];
    public List<GameInventory> children=>Panels.Select(p=>p.storage).Where(s=>s!=null).ToList();
    public MachineryPanel GetPanel(int i)=>Panels[i];
    public GameInventory GetStorage(int i)=>children[i];
    public MachineryPanelRow SetColumns(int c){columns=c;return this;}
    public MachineryPanelRow Add(MachineryPanel p){Panels.Add(p);return this;}
}
public class PlayerStore {
    public enum StoreState { MORNING, OPEN, CLOSED }
    public StoreState storeState;
    public bool IsLoadingSave,skipIntro;
    public StoreClientManager storeClientManager=new();
    public StoreClient currentClientInstance=new();
    public int attractiveness=100;
    public int GetCurrentStoreAttractiveness()=>attractiveness;
    public int GetShowcaseTypeVisitorCount()=>1;
    public List<KeyValuePair<string,int>> types=new();
    public List<KeyValuePair<string,int>> GetTypesByValue(List<GameItem> items,object typesList)=>types;
    public void OnShutterOpened(){}
    public void BuyItemFromTable(){}
    public void OnItemBought(GameItem gameItem,int cost){}
    public void SellItem(GameItem item){}
    public int GetWholesalePrice()=>100;
    public void GetNextClient(){}
    public void AddDirectSellingItemToTable(string identifier,bool a,bool b,bool c,int n){}
    public static PlayerStore Instance;
    public static bool HasInstance=>Instance!=null;
}
public class StoreStation {
    public static StoreStation Instance=new();
    public int dayCounter;
}
public class EmporiumEntry {
    public static EmporiumEntry Instance;
    public GameItem cassettePlayer;
    public GameInventory showcaseElement=new(),backInvinvElement=new();
    public List<GameItem> GetBackInvItems()=>backInvinvElement.childItems;
    public List<GameItem> GetAllNonOwnedItem()=>GetBackInvItems().Where(i=>!GeneralHelper.IsItemOwned(i)).ToList();
}
public static class PowerHelper {
    public static int TryRemoveEnergy(GameItem item,int amount,bool bandwidth){
        int used=Math.Min(item.energy,bandwidth?1:amount);
        item.energy-=used;
        return used;
    }
}
public static class CassetteHelper {
    public static HashSet<string> owned=new();
    public static HashSet<string> GetOwnedCassetteIds()=>owned;
}
public class StoreClient {
    public enum ClientIntent {BUY,SELL,SELLNBUY}
    public ClientIntent clientIntent=ClientIntent.SELLNBUY;
    public string identifier="buyer",spriteName,sourceModId,attractedType,attractedItemId;
    public bool isAug,useClientBudget,isMultiBuyDisabled,staysAfterFailedBargain;
    public StoreClient GetClientBlueprint()=>this;
    public int GetBudget()=>1000;
}
public class StoreClientManager {
    public List<StoreClient> clientStack=new();
    public bool reject;
    public static bool IsClientBlockedByPopCulture(StoreClient c)=>false;
    public void AddClient(StoreClient storeClient){if(!reject) clientStack.Add(storeClient);}
    public void HandleShowcaseClient(){}
    public void HandleNormalClient(){}
}
public class ShowcaseHelper {
    public static string CreateClientByStockType(string type)=>type;
    public static void GetDisplayCasePrediction(){}
}
public class TypeHelper { public static object MAJOR_TYPES_LIST; }
public class StoreClientListDict { public static StoreClient CreateStoreClient(string id)=>new(){identifier=id}; }
public class StoreClientList { public void PlaceSupplierInventory(){} }
public class RNG { public static int GetRandomInt(int a,int b)=>b; }
public class NegociationUIManager { public void BuyMultipleItem(){} public void SellMultiple(){} public void OnWholesaleClick(){} }
public class BargainUIManager {}
public class ItemFeature {
    public enum FeatureType { Special }
    public FeatureType featureType;
    public string identifier,category,label,actual;
    public bool isExposable=true;
    public ValueStage stage;
    public int modifier;
    public void SetValueStage(ValueStage v)=>stage=v;
    public void SetPublicDisplay(string v)=>label=v;
    public void SetActualDisplay(string v)=>actual=v;
    public void SetValueModifier(int v)=>modifier=v;
    public enum ValueStage { Innate,Market,Final } public int mod; public void SetPreExposedValueMod(int value)=>mod=value; }
public class ItemFeatureList { public void ConfrontSucessDiscount(){} }
public class InspectableHelper { public static void OnConfrontSuccess(GameItem gameItem){} }
public class InspectionUIManager { public void OnConfrontFailed(){} }
public class StoreReputation { public static int rep; public static void ModReputation(string f,int n,bool b)=>rep+=n; }
public class DumpingGroundLocation { public void Arrive(){} public void Leave(){} }
public class ScavHelper { public void GetMaxScavAttempts(){} }
public class MachineProgressHelper { public void ContinueProgressTypeMachine(){} }
public class RecyclerHelper { public void GetItemsPerNight(){} public static bool IsRecycler(GameItem machine)=>true; }
