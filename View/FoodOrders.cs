using Godot;
using Sovereign.Core;
using Resource=Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ToggleFoodAutomation(int id)
    {
        var plan=Sim.FoodPlan(id);
        if (!plan.Automation && !plan.PausedByPlayer &&
            !(plan.Hunt||plan.Forage||plan.Fish||plan.Herd||plan.Farm||plan.Process||plan.Build||plan.Distribute||plan.Military))
            SetFoodMode(id,2);
        else Sim.SetFoodAutomation(id,!plan.Automation);
    }
    private void SetFoodMode(int id,int mode)
    {
        var p=Sim.FoodPlan(id);
        bool active=mode!=0;
        p.PausedByPlayer=false;
        p.Automation=p.Fish=p.Forage=p.Hunt=p.Herd=p.Farm=p.Process=p.Preserve=p.Distribute=p.Military=active;
        p.Build=p.AutoAnnexes=mode==2;
        foreach(var company in Sim.State.Companies.Values.Where(c=>!c.Archived&&c.Nation==id))
            Sim.SetAutomaticSupply(company,active&&Sim.HasLocalInventories);
        Sim.ReconcileWorkforce(id);
    }
    private void ShowFoodOrders(VBoxContainer body,string tab,Nation nation,FoodPolicy p,Action<string> say)
    {
        int n=nation.Id;
        void Line(string text,Color? color=null)=>NationText.Paragraph(body,text,15,color);
        Button ActionButton(Node row,string text,Action press)
        {
            var b=Ui.Button(row,text,press);
            b.Disabled=Spectating;
            return b;
        }
        void Toggle(Node row,string name,bool enabled,Action<bool> change)
        {
            var b=ActionButton(row,name+(enabled?" · On":" · Off"),()=>{change(!enabled);ShowFood(tab);});
            b.ToggleMode=true;b.SetPressedNoSignal(enabled);Ui.Accent(b);
        }
        void Pick<T>(Node parent,string label,T current,Action<T> changed) where T:struct,Enum
        {
            var row=Ui.Row(parent);
            Ui.Text(row,label).CustomMinimumSize=new(230,0);
            var select=new OptionButton{Disabled=Spectating,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            var options=Enum.GetValues<T>();
            foreach(var option in options)select.AddItem(FoodCatalog.Label(option));
            row.AddChild(select);
            select.Select(Array.IndexOf(options,current));
            select.ItemSelected+=i=>changed(options[i]);
        }
        void Target(Node row,string label,int value,int low,int high,Action<int> change)
        {
            Ui.Text(row,label,14,Ui.Muted);
            var edit=new SpinBox{Value=value,MinValue=low,MaxValue=high,Step=1,Editable=!Spectating,CustomMinimumSize=new(105,0)};
            row.AddChild(edit);
            edit.ValueChanged+=v=>change((int)v);
        }
        if(tab=="Policies")
        {
            var modes=Ui.Row(body);
            foreach(var (title,id) in new[]{("Fully manual",0),("Assisted",1),("Fully automatic",2)})
                ActionButton(modes,title,()=>{SetFoodMode(n,id);ShowFood(tab);});
            Line("Assisted manages existing sites. Fully automatic can also plan food buildings and pay for upgrades. Set individual services below for a custom policy.",Ui.Muted);
            var jobs=Ui.Row(body);
            Toggle(jobs,"Hunt",p.Hunt,v=>p.Hunt=v);
            Toggle(jobs,"Forage",p.Forage,v=>p.Forage=v);
            Toggle(jobs,"Fish",p.Fish,v=>p.Fish=v);
            Toggle(jobs,"Herd",p.Herd,v=>p.Herd=v);
            Toggle(jobs,"Farm",p.Farm,v=>p.Farm=v);
            Toggle(jobs,"Build",p.Build,v=>p.Build=v);
            var routes=Ui.Row(body);
            Toggle(routes,"Process",p.Process,v=>p.Process=v);
            Toggle(routes,"Preserve",p.Preserve,v=>p.Preserve=v);
            Toggle(routes,"Redistribute",p.Distribute,v=>p.Distribute=v);
            Toggle(routes,"Supply army",p.Military,v=>{
                p.Military=v;
                foreach(var c in Sim.State.Companies.Values.Where(c=>c.Nation==n&&!c.Archived))
                {
                    Sim.SetAutomaticSupply(c,v&&p.Automation&&Sim.HasLocalInventories);
                    c.ResumeFoodSupply=v&&!p.Automation&&Sim.HasLocalInventories;
                }
            });
            if(!p.Automation||nation.Administration.Paused)Line("Automatic work is paused. Enable Auto food and resume administration in Overview to activate these services.",Ui.Gold);
            Toggle(Ui.Row(body),"Automatic disaster precautions",p.Precautions,v=>p.Precautions=v);
            Line("Spend nearby supplies to protect threatened farms or herds when automatic work is enabled and twice the cost is available.",Ui.Muted);
            Pick(body,"Preferred livelihood",p.Focus,v=>p.Focus=v);
            Pick(body,"Meal allocation",p.Distribution,v=>Sim.SetFoodDistribution(n,v));
            Line("Emergency portions stretch food by reducing meal size. Military priority reduces civilian portions and releases depot reserves for soldiers. Civilian priority protects three extra days of meals.",Ui.Muted);
            Line("Vulnerable first gives children, elders, injured and severely hungry residents up to twice the ordinary share during shortages. No one receives more than a full meal.",Ui.Muted);
            Pick(body,"Exports and imports",p.Trade,v=>p.Trade=v);
            Line("Surplus protects at least five days. Protect keeps your full target. Import also requests emergency purchases. Free permits sales below the target. Export ban stops new shipments.",Ui.Muted);
            var goals=Ui.Row(body);
            Target(goals,"Storage target (days)",p.ReserveDays,1,180,v=>p.ReserveDays=v);
            Target(goals,"Emergency floor (days)",p.EmergencyDays,0,30,v=>p.EmergencyDays=v);
            Toggle(goals,"Release reserves",p.ReleaseReserve,v=>p.ReleaseReserve=v);
            Line("When reserves are locked, regular meals can fall short even with food in store. Turn on release to use the emergency stock.",Ui.Gold);
        }
        if(tab=="Distribution")
        {
            Line(Sim.HasLocalInventories?"Local distribution · residents need a route to a stocked depot. A relief order sends an idle carrier from a depot with a surplus.":"National distribution · all towns draw from one stockpile. Choose local inventories in the nation designer to manage physical depots.");
            if(Sim.HasLocalInventories)ActionButton(body,"Send emergency delivery",()=>say(Sim.RequestFoodRelief(n)));
            foreach(var s in Sim.Food.Stores.Values.Where(s=>s.Nation==n&&s.Bulk>.001f))
            {
                var row=Ui.Row(body);
                if(Sim.State.Buildings.TryGetValue(s.Site,out var site))
                    Ui.Button(row,$"{site.Kind} #{site.Id}",()=>{CloseOverlay();Camera.Focus(site.Position);});
                Ui.Text(row,$"{s.Edible:0.#} edible   ·   {s.Bulk-s.Edible:0.#} raw and material   ·   {Sim.FoodReserved(s.Site):0.#} committed");
            }
            foreach(var c in Sim.State.Citizens.Values.Where(c=>c.Nation==n&&c.Freight?.Material==Resource.Food))
                Line($"{c.PersonalName}   ·   #{c.Freight!.Origin} → #{c.Freight.Destination}   ·   {c.Cargo:0.#} {FoodCatalog.Get(c.Freight.Workshop?.Ingredient??c.CargoLots?.FirstOrDefault()?.Kind??FoodKind.Provisions).Name} carried");
        }
        if(tab=="Military supplies")
        {
            var units=Sim.State.Citizens.Values.Where(c=>c.Nation==n&&c.Unit!=null).ToArray();
            Line($"{units.Length} soldiers   ·   {units.Count(c=>c.Company==0)} independent   ·   {units.Count(c=>c.ShortMeals>0)} missing meals   ·   {units.Sum(c=>c.Rations):0.#} packed");
            if(!Sim.HasLocalInventories)Line("Soldiers share national meals. Use local inventories to equip company carriers and issue personal packs.",Ui.Gold);
            else
            {
                Line("Carriers take preserved supplies first by default. Turn this off to use the earliest expiry. Independent soldiers use nearby depots.",Ui.Muted);
                Target(Ui.Row(body),"Days carried by new companies",p.ArmyDays,1,21,v=>p.ArmyDays=v);
                foreach(var c in Sim.State.Companies.Values.Where(c=>c.Nation==n&&!c.Archived))
                {
                    var supply=Sim.FieldSupply(c);
                    var row=Ui.Row(body);
                    var name=Ui.Text(row,c.Name,17,Ui.Gold,true);
                    name.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                    name.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
                    name.TooltipText=c.Name;
                    name.MouseFilter=Control.MouseFilterEnum.Pass;
                    Toggle(row,"Auto resupply",c.AutoResupply,v=>Sim.SetAutomaticSupply(c,v));
                    foreach(int days in new[]{3,7,14,21})
                        ActionButton(row,days==21?"Expedition":$"{days} days",()=>{c.ProvisionDays=days;c.SupplyReviewTick=0;ShowFood(tab);});
                    Line($"Target {c.ProvisionDays} d   ·   Average {supply.AverageDays:0.#} d   ·   Lowest {supply.LowestDays:0.#} d   ·   {supply.AtRisk} at risk   ·   {supply.Assigned} carriers");
                    if(!string.IsNullOrWhiteSpace(c.SupplyBlocker))Line(c.SupplyBlocker,Ui.Gold);
                    ShowFieldFood(body,c,Spectating);
                }
            }
            if(!Spectating)Ui.Button(body,"Manage companies",ShowCompanies);
        }
        if(tab=="Trade")
        {
            if(!Sim.HasDiplomacy){Line("Turn on diplomacy when creating a world to enable international food trade.");return;}
            var partners=Sim.State.Nations.Where(o=>o.Id!=n&&o.AbsorbedBy==null&&Sim.KnowsNation(n,o.Id)&&!Sim.MayFight(n,o.Id)).ToArray();
            if(partners.Length==0){Line("No known nation is currently at peace with you.");return;}
            Line("Food contracts • a carrier delivers goods over land. A supply treaty can also send grain by sea. Freshness and distance affect prices. Payment is due on arrival.",Ui.Muted);
            var row=Ui.Row(body);
            var recipient=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill, FitToLongestItem=false,
                ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
            foreach(var o in partners)recipient.AddItem(o.Name);
            row.AddChild(recipient);
            var products=Sim.Food.Stores.Values.Where(s=>s.Nation==n).SelectMany(s=>s.Lots).Select(l=>l.Kind).Distinct().Order().ToArray();
            var kind=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            row.AddChild(kind);
            foreach(var good in products)kind.AddItem(FoodCatalog.Get(good).Name);
            int quantity=3;
            var quote=NationText.Paragraph(body,"",14,Ui.Gold);
            void RefreshQuote()
            {
                recipient.TooltipText=partners[recipient.Selected].Name;
                quote.Text=products.Length==0?"No goods available for export.":Sim.FoodQuote(n,partners[recipient.Selected].Id,products[kind.Selected],quantity);
            }
            recipient.ItemSelected+=_=>RefreshQuote();
            kind.ItemSelected+=_=>RefreshQuote();
            Target(row,"Units",quantity,1,10,v=>{quantity=v;RefreshQuote();});
            RefreshQuote();
            var actions=Ui.Row(body);
            if(products.Length>0)foreach(bool gift in new[]{false,true})
                ActionButton(actions,gift?"Send food aid":"Offer shipment",()=>say(Sim.SendFood(n,partners[recipient.Selected].Id,products[kind.Selected],quantity,gift)));
            ActionButton(actions,"Request emergency imports",()=>say(Sim.RequestFoodImport(n)));
            ActionButton(actions,"Treaties",ShowNations);
            Line($"Export policy   {FoodCatalog.Label(p.Trade)}   ·   Food received today {p.Imports:0.#}   ·   Sent {p.Exports:0.#}",Ui.Gold);
        }
    }
}
