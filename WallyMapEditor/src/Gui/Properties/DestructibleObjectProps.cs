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

        bool propChanged = ShowAbstractAssetProps(dob, level, data);
        ImGui.Separator();
        propChanged |= ImGuiExt.DragDoubleHistory("HP", dob.HP, val => dob.HP = val, cmd, minValue: double.Epsilon);
        propChanged |= ImGuiExt.DragDoubleHistory("ImpulseDamageMult", dob.ImpulseDamageMult, val => dob.ImpulseDamageMult = val, cmd, minValue: 0);
        propChanged |= ImGuiExt.DragDoubleHistory("HurtThreshold", dob.HurtThreshold, val => dob.HurtThreshold = val, cmd, maxValue: dob.HP);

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
            ImGui.PushID("destroypower");
            if (dob.DestroyPower is not null)
            {
                if (ImGui.Button("Edit"))
                    ImGui.OpenPopup(POWER_POPUP_NAME);
                propChanged |= PowerEditPopup(data.PowerNames, dob.DestroyPower, val => dob.DestroyPower = val, cmd);
                ImGui.SameLine();
                if (ImGui.Button("Remove"))
                {
                    cmd.Add(new PropChangeCommand<string?>(val => dob.DestroyPower = val, dob.DestroyPower, null));
                    propChanged = true;
                }
            }
            else
            {
                ImGui.SameLine();
                if (ImGui.Button("Add"))
                {
                    dob.DestroyPower = "ProxMineTriggeredExplode";
                    propChanged = true;
                }
            }
            ImGui.PopID();
        }

        ImGui.Separator();
        ImGui.PushID("collisions");
        if (ImGui.CollapsingHeader("Collisions"))
        {
            propChanged |= ImGuiExt.EditArrayHistory("", dob.Collisions, val => dob.Collisions = val,
            () => CreateCollisionChild(dob, "Add new collision"),
            index =>
            {
                bool changed = false;
                if (index >= dob.Collisions.Length) return false;
                AbstractCollision child = dob.Collisions[index];
                if (ImGui.TreeNode($"{child.GetType().Name} {MapOverviewWindow.GetExtraObjectInfo(child)}###props"))
                {
                    changed |= ShowProperties(child, level, data);
                    ImGui.TreePop();
                }

                if (ImGui.Button($"Select##select"))
                    selection.Object = child;
                ImGui.SameLine();

                return changed;
            }, cmd);
        }
        ImGui.PopID();

        ImGui.Separator();
        ImGui.PushID("assets");
        if (ImGui.CollapsingHeader("Base Assets"))
        {
            ImGui.PushID("base");
            propChanged |= AssetChildList(dob, dob.AssetChildren, val => dob.AssetChildren = val, DestructibleObjectChildTypeEnum.BASE, level, data);
            ImGui.PopID();
        }
        ImGui.Separator();
        if (ImGui.CollapsingHeader("Hurt Assets"))
        {
            ImGui.PushID("hurt");
            propChanged |= AssetChildList(dob, dob.AssetChildren, val => dob.AssetChildren = val, DestructibleObjectChildTypeEnum.HURT, level, data);
            ImGui.PopID();
        }
        ImGui.Separator();
        if (ImGui.CollapsingHeader("Trim Assets"))
        {
            ImGui.PushID("trim");
            propChanged |= AssetChildList(dob, dob.AssetChildren, val => dob.AssetChildren = val, DestructibleObjectChildTypeEnum.TRIM, level, data);
            ImGui.PopID();
        }
        ImGui.PopID();

        return propChanged;
    }

    private static bool AssetChildList(DestructibleObject dob, DestructibleObject.AssetChild[] assets, Action<DestructibleObject.AssetChild[]> setAssets, DestructibleObjectChildTypeEnum type, EditorLevel level, PropertiesWindowData data)
    {
        CommandHistory cmd = level.CommandHistory;
        SelectionContext selection = level.Selection;

        return ImGuiExt.EditArrayHistory("", assets, setAssets,
        () => CreateNewDestructibleObjectAssetChild(dob, type),
        index =>
        {
            if (index != 0)
                ImGui.Separator();
            DestructibleObject.AssetChild child = assets[index];
            bool changed = false;
            if (ImGui.TreeNode($"{child.GetType().Name} {MapOverviewWindow.GetExtraObjectInfo(child)}###props"))
            {
                changed |= ShowProperties(child, level, data);
                ImGui.TreePop();
            }

            if (ImGui.Button($"Select##select"))
                selection.Object = child;
            ImGui.SameLine();

            return changed;
        }, cmd);
    }

    private static Maybe<DestructibleObject.AssetChild> CreateNewDestructibleObjectAssetChild(DestructibleObject parent, DestructibleObjectChildTypeEnum type)
    {
        Maybe<DestructibleObject.AssetChild> result = new();
        if (ImGui.Button("Add new asset"))
        {
            Asset @base = DefaultAsset(parent.X, parent.Y);
            result = new DestructibleObject.AssetChild()
            {
                AssetName = @base.AssetName,
                X = @base.X,
                Y = @base.Y,
                W = @base.W,
                H = @base.H,
                Type = type,
            };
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
            AssetChildren = [
                new() { Type = DestructibleObjectChildTypeEnum.BASE, AssetName = "../LostLabyrinth/Platform_Teros1.png", X = -width / 2, Y = -height / 2, W = width, H = height },
                new() { Type = DestructibleObjectChildTypeEnum.HURT, AssetName = "../LostLabyrinth/Platform_Teros4.png", X = -width / 2, Y = -height / 2, W = width, H = height },
                new() { Type = DestructibleObjectChildTypeEnum.TRIM, AssetName = "../Batavia/BAT_Mist1.png", X = -width / 2, Y = -height / 2, W = width, H = height },
            ],
        };
        foreach (AbstractCollision col in result.Collisions) col.Parent = result;
        foreach (DestructibleObject.AssetChild ass in result.AssetChildren) ass.Parent = result;
        return result;
    }
}