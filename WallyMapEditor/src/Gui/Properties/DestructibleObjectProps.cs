using WallyMapSpinzor2;
using ImGuiNET;
using System;

namespace WallyMapEditor;

partial class PropertiesWindow
{
    public static bool ShowDestructibleObjectProps(DestructibleObject dob, EditorLevel level, PropertiesWindowData data)
    {
        CommandHistory cmd = level.CommandHistory;
        SelectionContext selection = level.Selection;
        LevelDesc ld = level.Level.Desc;

        bool propChanged = false;

        ImGui.Separator();
        RemoveButton(dob, level);
        ImGui.Separator();

        propChanged |= ImGuiExt.DragDoubleHistory("X", dob.X, val => dob.X = val, cmd);
        propChanged |= ImGuiExt.DragDoubleHistory("Y", dob.Y, val => dob.Y = val, cmd);
        // TODO: wait until it's in the game to see if we should support scaleX/scaleY/rotation
        // ImGui.Separator();
        // propChanged |= ImGuiExt.DragDoubleHistory("ScaleX", dob.ScaleX, val => dob.ScaleX = val, cmd, speed: 0.01f);
        // propChanged |= ImGuiExt.DragDoubleHistory("ScaleY", dob.ScaleY, val => dob.ScaleY = val, cmd, speed: 0.01f);
        // ImGui.Separator();
        // propChanged |= ImGuiExt.DragDoubleHistory("Rotation", dob.Rotation, val => dob.Rotation = BrawlhallaMath.SafeMod(val, 360.0), cmd, speed: 0.1f);

        ImGui.Separator();
        propChanged |= ImGuiExt.DragDoubleHistory("HP", dob.HP, val => dob.HP = val, cmd, minValue: double.Epsilon);
        propChanged |= ImGuiExt.DragDoubleHistory("ImpulseDamageMult", dob.ImpulseDamageMult, val => dob.ImpulseDamageMult = val, cmd);
        propChanged |= ImGuiExt.DragDoubleHistory("HurtThreshold", dob.HurtThreshold, val => dob.HurtThreshold = val, cmd, maxValue: 0.000001);

        if (data.PowerNames is null)
        {
            ImGui.Text("In order to edit the DestroyPower, import powerTypes.csv");
            ImGui.Spacing();
            ImGui.Text("DestroyPower: " + dob.DestroyPower);
        }
        else
        {
            ImGui.Text($"DestroyPower: {dob.DestroyPower}");
            ImGui.SameLine();
            if (dob.DestroyPower is not null)
            {
                if (ImGui.Button("Edit##destroyPower"))
                    ImGui.OpenPopup(POWER_POPUP_NAME);
                propChanged |= PowerEditPopup(data.PowerNames, dob.DestroyPower, val => dob.DestroyPower = val, cmd);
                ImGui.SameLine();
                if (ImGui.Button("Remove##destroypower"))
                {
                    cmd.Add(new PropChangeCommand<string?>(val => dob.DestroyPower = val, dob.DestroyPower, null));
                    propChanged = true;
                }
            }
            else
            {
                ImGui.SameLine();
                if (ImGui.Button("Add##destroypower"))
                {
                    dob.DestroyPower = "ProxMineTriggeredExplode";
                    propChanged = true;
                }
            }
        }

        ImGui.Separator();
        if (ImGui.CollapsingHeader("Collisions"))
        {
            propChanged |= ImGuiExt.EditArrayHistory("##cols", dob.Collisions, val => dob.Collisions = val,
            () => CreateCollisionChild(dob, "Add new collision"),
            index =>
            {
                bool changed = false;
                if (index >= dob.Collisions.Length) return false;
                AbstractCollision child = dob.Collisions[index];
                if (ImGui.TreeNode($"{child.GetType().Name} {MapOverviewWindow.GetExtraObjectInfo(child)}###dobcol{child.GetHashCode()}"))
                {
                    changed |= ShowProperties(child, level, data);
                    ImGui.TreePop();
                }

                if (ImGui.Button($"Select##dyncol{child.GetHashCode()}"))
                    selection.Object = child;
                ImGui.SameLine();

                return changed;
            }, cmd);
        }

        ImGui.PushID("assets");
        ImGui.Separator();
        if (ImGui.CollapsingHeader("Base Assets"))
        {
            ImGui.PushID("base");
            propChanged |= AssetChildList(dob, dob.Assets, val => dob.Assets = val, level, data);
            ImGui.PopID();
        }
        ImGui.Separator();
        if (ImGui.CollapsingHeader("Hurt Assets"))
        {
            ImGui.PushID("hurt");
            propChanged |= AssetChildList(dob, dob.HurtAssets, val => dob.HurtAssets = val, level, data);
            ImGui.PopID();
        }
        ImGui.Separator();
        if (ImGui.CollapsingHeader("Trim Assets"))
        {
            ImGui.PushID("trim");
            propChanged |= AssetChildList(dob, dob.TrimAssets, val => dob.TrimAssets = val, level, data);
            ImGui.PopID();
        }
        ImGui.PopID();

        return propChanged;
    }

    private static bool AssetChildList(DestructibleObject dob, Asset[] assets, Action<Asset[]> setAssets, EditorLevel level, PropertiesWindowData data)
    {
        CommandHistory cmd = level.CommandHistory;
        SelectionContext selection = level.Selection;

        return ImGuiExt.EditArrayHistory("", assets, setAssets,
        () => CreateNewDestructibleObjectAssetChild(dob),
        index =>
        {
            if (index != 0)
                ImGui.Separator();
            Asset child = assets[index];
            bool changed = false;
            if (ImGui.TreeNode($"{child.GetType().Name} {MapOverviewWindow.GetExtraObjectInfo(child)}###dobasset{child.GetHashCode()}"))
            {
                changed |= ShowProperties(child, level, data);
                ImGui.TreePop();
            }

            if (ImGui.Button($"Select##dobchild{child.GetHashCode()}"))
                selection.Object = child;
            ImGui.SameLine();

            return changed;
        }, cmd);
    }

    private static Maybe<Asset> CreateNewDestructibleObjectAssetChild(DestructibleObject parent)
    {
        Maybe<Asset> result = new();
        if (ImGui.Button("Add new asset"))
        {
            result = DefaultAsset(parent.X, parent.Y);
            result.DoIfSome(a => a.Parent = parent);
        }
        return result;
    }

    public static DestructibleObject DefaultDestructibleObject(double posX, double posY)
    {
        double width = 400;
        double height = 120;

        DestructibleObject result = new()
        {
            X = posX,
            Y = posY,
            HP = 100,
            HurtThreshold = 50,
            // box
            Collisions = [
                // top
                new HardCollision() { X1 = -width / 2, X2 = width / 2, Y1 = -height / 2, Y2 = -height / 2 },
                // bottom
                new HardCollision() { X1 = -width / 2, X2 = width / 2, Y1 = height / 2, Y2 = height / 2 },
                // left
                new HardCollision() { X1 = -width / 2, X2 = -width / 2, Y1 = -height / 2, Y2 = height / 2 },
                // right
                new HardCollision() { X1 = width / 2, X2 = width / 2, Y1 = -height / 2, Y2 = height / 2 },
            ],
            Assets = [new() { AssetName = "../LostLabyrinth/Platform_Teros1.png", X = -width / 2, Y = -height / 2, W = width, H = height }],
            HurtAssets = [new() { AssetName = "../LostLabyrinth/Platform_Teros4.png", X = -width / 2, Y = -height / 2, W = width, H = height }],
            TrimAssets = [new() { AssetName = "../Batavia/BAT_Mist1.png", X = -width / 2, Y = -height / 2, W = width, H = height }],
        };
        foreach (AbstractCollision col in result.Collisions) col.Parent = result;
        foreach (Asset ass in result.Assets) ass.Parent = result;
        foreach (Asset ass in result.HurtAssets) ass.Parent = result;
        foreach (Asset ass in result.TrimAssets) ass.Parent = result;
        return result;
    }
}