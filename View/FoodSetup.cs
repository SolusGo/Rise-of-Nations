using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private FoodSettings _foodRules=new();
    private int _foodPreset=1;
    private Button _foodButton=null!;

    private void ConfigureFood(Control parent)
    {
        FoodSettings settings=_foodRules;
        int preset=_foodPreset;
        var dialog=new ConfirmationDialog { Name="FoodSetup",Title="The Untamed World · Food and survival",OkButtonText="Apply food rules",Exclusive=true };
        parent.AddChild(dialog);
        dialog.GetCancelButton().Text="Cancel";
        var body=Ui.Column(dialog,9);
        body.CustomMinimumSize=new(670,0);
        var head=Ui.Row(body,8);
        Heraldry.Mark(head,"Food",27);
        Ui.Text(head,"World preset",20,Ui.Gold,true);
        var presets=Picker(head,["Classic SOVEREIGN","Standard simulation · recommended","Survival","Abundant world","Realistic ecology","Sandbox"]);
        presets.Select(preset);
        var text=Ui.Text(body,"",14,Ui.Muted);
        text.ClipText=true;
        text.CustomMinimumSize=new(640,22);
        var scroll=new ScrollContainer{CustomMinimumSize=new(0,350),SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        body.AddChild(scroll);
        var list=Ui.Column(scroll,7);
        list.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        void Populate()
        {
            Ui.Clear(list);
            text.Text=preset switch{
                0=>"Use the original shared Food rules with no wildlife or spoilage.",
                2=>"Start with limited supplies. Winters and predators are more dangerous.",
                3=>"More game and starting supplies, slower decay and more forgiving hunger.",
                4=>"Stricter hunting pressure, grazing limits, seasonality and storage losses.",
                5=>"Unrestricted wildlife and starting equipment. Adjust any option below.",
                _=>"Regional wildlife and automatic food management. Change orders during play."};
            void Pick(string label,string[] options,int selected,Action<int> set)
            {
                var row=Ui.Row(list,8);
                Ui.Text(row,label,15).CustomMinimumSize=new(270,0);
                var picker=Picker(row,options);
                picker.Select(selected);
                picker.ItemSelected+=i=>set((int)i);
            }
            void Choice(string label,float value,float[] values,string[] names,Action<float> set)
            {
                int closest=Enumerable.Range(0,values.Length).MinBy(i=>Math.Abs(values[i]-value));
                Pick(label,names,closest,i=>set(values[i]));
            }
            void Switch(string label,bool on,Action<bool> set)=>Pick(label,["Off","On"],on?1:0,i=>set(i==1));
            void Number(string label,float value,double max,Action<float> set)
            {
                var row=Ui.Row(list,8);
                Ui.Text(row,label).CustomMinimumSize=new(270,0);
                var amount=new SpinBox{MinValue=0,MaxValue=max,Step=5,Value=value*100,Suffix="%",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                amount.ValueChanged+=v=>set((float)(v/100));
                row.AddChild(amount);
            }
            Pick("Food complexity",Enum.GetNames<FoodComplexity>(),(int)settings.Complexity,i=>{
                settings=settings with{Complexity=(FoodComplexity)i};
                Populate();
            });
            if(settings.Complexity==FoodComplexity.Classic)return;
            Switch("Automatic food management",settings.Automatic,v=>settings=settings with{Automatic=v});
            Pick("Economy preference",Enum.GetNames<FoodFocus>(),(int)settings.Focus,v=>settings=settings with{Focus=(FoodFocus)v});
            Choice("Wildlife density",settings.Density,[0,.25f,.65f,1,2,3],["None","Scarce","Low","Normal","Abundant","Extremely abundant"],v=>settings=settings with{Density=v});
            Choice("Predators",settings.Predators,[0,.4f,1,1.6f,2.5f],["Disabled","Passive","Normal","Aggressive","Extremely aggressive"],v=>settings=settings with{Predators=v});
            Number("Reproduction · normal 100%",settings.Reproduction,400,v=>settings=settings with{Reproduction=v});
            Choice("Hunting pressure",settings.Pressure,[.6f,1,1.4f],["Relaxed","Normal","Realistic"],v=>settings=settings with{Pressure=v});
            Pick("Extinction",["Disabled","Local extinction","Permanent extinction"],settings.PermanentExtinction?2:settings.Recolonise?1:0,v=>settings=settings with{PermanentExtinction=v==2,Recolonise=v==1});
            Choice("Spoilage",settings.Spoilage,[0,.5f,1,1.4f,2],["Disabled","Reduced","Normal","Increased","Realistic"],v=>settings=settings with{Spoilage=v});
            Choice("Seasonal effects",settings.Seasons,[0,.5f,1,1.6f],["Disabled","Mild","Normal","Severe"],v=>settings=settings with{Seasons=v});
            Choice("Disasters",settings.Disasters,[0,.35f,1,1.5f,3],["Disabled","Rare","Normal","Frequent","Extreme"],v=>settings=settings with{Disasters=v});
            Choice("Disaster severity",settings.Severity,[.5f,1,1.5f,2],["Mild","Normal","Harsh","Severe"],v=>settings=settings with{Severity=v});
            Pick("Soil fertility",["Simplified","Standard","Detailed"],settings.Fertility,v=>settings=settings with{Fertility=v});
            Pick("Livestock care",["Simplified","Standard","Detailed"],settings.Livestock,v=>settings=settings with{Livestock=v});
            Choice("Hunger",settings.Hunger,[0,.65f,1,1.4f,2],["Disabled","Forgiving","Normal","Harsh","Survival"],v=>settings=settings with{Hunger=v});
            Number("Starting food · standard 100%",settings.StartingFood,500,v=>settings=settings with{StartingFood=v});
            Switch("Starting livestock",settings.StartingLivestock,v=>settings=settings with{StartingLivestock=v});
            Switch("Starting seeds",settings.StartingSeeds,v=>settings=settings with{StartingSeeds=v});
            Switch("Hunting equipment",settings.HuntingGear,v=>settings=settings with{HuntingGear=v});
            Switch("Agricultural equipment",settings.FarmGear,v=>settings=settings with{FarmGear=v});
            Switch("Regional wildlife",settings.Regional,v=>settings=settings with{Regional=v});
            Switch("Prehistoric megafauna",settings.Mammoths,v=>settings=settings with{Mammoths=v});
            Switch("Seasonal migration",settings.Migration,v=>settings=settings with{Migration=v});
            Switch("Protected opening",settings.Protection,v=>settings=settings with{Protection=v});
        }
        presets.ItemSelected+=i=>{preset=(int)i;settings=FoodSettings.Preset(preset);Populate();scroll.ScrollVertical=0;};
        Populate();
        dialog.Confirmed+=()=>{
            _foodRules=settings;_foodPreset=preset;
            _foodButton.Text="Food · "+settings.Complexity;
        };
        dialog.VisibilityChanged+=()=>{if(!dialog.Visible)dialog.QueueFree();};
        dialog.PopupCentered(new(704,516));
    }
}
