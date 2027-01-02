using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageRegiments(IEnumerable<string> args)
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        var home = Sim.State.Nations[0];
        if (args.FirstOrDefault(a => a.StartsWith("--dress-government=")) is { } option)
        {
            var government = Enum.Parse<Government>(option.Split('=')[1]);
            home.Profile = home.Profile! with { Government = government };
        }
        Point centre = home.Capital + new Point(-16, 2);
        Camera.Focus(centre, true);
        Camera.Zoom(20);
        Camera.Animate(1, default, 0);
        var roles = Enum.GetValues<UnitKind>();
        var crew = Sim.State.Citizens.Values.Where(c => c.Adult).Take(roles.Length).ToArray();
        if (crew.Length != roles.Length) throw new InvalidOperationException("Incomplete muster.");
        for (int i=0; i<crew.Length; i++)
        {
            var c = crew[i];
            c.Unit = roles[i];
            c.Nation = 0;
            c.Workplace = 0;
            c.Cargo = 0;
            c.GatherTarget = null;
            c.Activity = Activity.Fighting;
            float x = (i%4-1.5f)*2.85f, z = (i/4)*4.94f-1.02f;
            c.Position = centre + new Point(.961f*x+.276f*z, -.276f*x+.961f*z);
            c.CombatAim = c.Position + (roles[i] switch
            {
                UnitKind.Archer => new Point(2.75f,1.1f),
                UnitKind.Spearman => new Point(-1.55f,2.41f),
                UnitKind.Scout => new Point(-.84f,2.6f),
                _ => new Point(.64f-.05f*x, 2.7f)
            });
        }
        for (int i=0; i<18; i++) CombatFrame(1/30f);
    }

    private void VerifyMilitaryDress()
    {
        Mount(Simulation.New(_rules, DefaultSeed, world:WorldSettings.Standard with
            { Ages = new AgesSettings(Start:3) }), true);
        StageRegiments([]);
        _view.Units.CheckMilitaryDress();
        string before = Sim.Save();
        CombatFrame(1/30f);
        if (Sim.Save()!=before) throw new InvalidOperationException("Rendering mutated campaign state.");
        var home = Sim.State.Nations[0];
        home.Profile = home.Profile! with { Government = Government.Theocracy };
        home.Knowledge!.Age = 13;
        CombatFrame(1/30f);
        _view.Units.CheckMuster(13,Government.Theocracy);
        GD.Print("Military dress passed. Eight roles, three distances, all ages and governments, live changes and save neutrality.");
    }
}

internal sealed partial class UnitView
{
    internal void CheckMuster(int age, Government government)
    {
        var dress = _liveries[0];
        var rule = _sim.Rules.Nations.Governments[government];
        if (dress.Age!=age || dress.Serial!=RegisterNumber(government,rule))
            throw new InvalidOperationException("Stale uniform after a change of period or government.");
        foreach (var role in Branches)
        {
            int i = (int)role;
            if (_coats[i].Count==0 || _coats[i].Count!=_caps[i].Count)
                throw new InvalidOperationException($"Incomplete {role} uniform.");
        }
    }

    internal void CheckMilitaryDress()
    {
        CheckMuster(3,_sim.State.Nations[0].Profile!.Government);
        var all = _sim.Rules.Nations.Governments;
        var sample = new Livery();
        var emblems = new HashSet<float>();
        foreach (var (id, rule) in all)
        {
            int number = RegisterNumber(id,rule);
            var finishes = new HashSet<Color>();
            for (int age=1; age<=16; age++)
            {
                sample.Update(age, DressFamily(id,rule), number, Colors.DarkGreen);
                int code = (int)(sample.Plate.A*1024);
                if (code%32!=age || code/32!=(int)sample.Family ||
                    sample.Reinforced.A!=sample.Plate.A+.5f || !finishes.Add(sample.Steel))
                    throw new InvalidOperationException($"Invalid {id} dress for age {age}.");
            }
            if (sample.Coats[0].A*1024!=number || !emblems.Add(sample.Coats[0].A))
                throw new InvalidOperationException($"Invalid or duplicate insignia for {id}.");
        }
        sample.Update(0, GovernmentGroup.Traditional, 1, Colors.Red);
        if (sample.Age!=6) throw new InvalidOperationException("Classic campaign appearance missing.");
        GD.Print($"Tested {emblems.Count} national patterns in {Periods.Length} ages.");

        void Distinct(string layer, Func<UnitKind,Mesh> create, int budget)
        {
            var silhouettes = new List<Vector3[]>();
            foreach (var role in Branches)
            {
                using var model = create(role);
                var points = model.GetFaces();
                if (model.GetSurfaceCount()!=1 || points.Length==0 || points.Length>3*budget ||
                    points.Any(p=>!p.IsFinite()) || silhouettes.Any(s=>s.SequenceEqual(points)))
                    throw new InvalidOperationException($"Invalid or duplicate {role} {layer} ({points.Length/3} triangles).");
                silhouettes.Add(points);
            }
            GD.Print($"{layer} up to {silhouettes.Max(s=>s.Length)/3} triangles.");
        }
        Distinct("coat", k=>UnitModels.MilitaryCoat(k,false), 380);
        Distinct("headgear", k=>UnitModels.Headgear(k,false), 160);
        Distinct("close coat", k=>UnitModels.MilitaryCoat(k,true), 760);
        Distinct("close headgear", k=>UnitModels.Headgear(k,true), 330);
        Distinct("map", UnitModels.MilitarySilhouette, 60);
    }
}
