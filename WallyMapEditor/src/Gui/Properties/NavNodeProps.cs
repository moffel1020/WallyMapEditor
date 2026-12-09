using System;
using System.Linq;
using System.Collections.Generic;
using WallyMapSpinzor2;
using ImGuiNET;

namespace WallyMapEditor;

public partial class PropertiesWindow
{
    public static bool ShowNavNodeProps(NavNode n, EditorLevel level)
    {
        CommandHistory cmd = level.CommandHistory;
        SelectionContext selection = level.Selection;
        LevelDesc ld = level.Level.Desc;

        if (n.Parent is not null)
        {
            ImGui.Text("Parent DynamicNavNode: ");
            ImGui.SameLine();
            if (ImGui.Button($"PlatID {n.Parent.PlatID}"))
                selection.Object = n.Parent;
            ImGui.Separator();
        }
        bool propChanged = false;
        ImGui.Text("NavID: " + n.NavID);

        bool removed = RemoveButton(n, level);
        ImGui.Separator();

        string newIDText = ImGuiExt.InputText("Change NavID", n.NavID.ToString(), flags: ImGuiInputTextFlags.CharsDecimal);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("If the new ID already exists this NavID will not be renamed");

        if (!removed && uint.TryParse(newIDText, out uint newID))
        {
            if (!NavIDExists(newID, ld))
            {
                cmd.Add(new PropChangeCommand<uint>(val => RenameNavID(n, val, ld), n.NavID, newID), false);
            }
        }

        propChanged |= ImGuiExt.GenericStringComboHistory("NavType", n.Type, val => n.Type = val,
            NavTypeToString, ParseNavTypeString,
            Enum.GetValues<NavNodeTypeEnum>(), cmd);

        ImGui.Separator();
        ImGui.Text("Path:");

        // TODO: this is bad UX. it should be easy to select another navnode.
        const int BUTTONS_PER_LINE = 8;
        Action? remove = null;
        for (int i = 0; i < n.Path.Length; i++)
        {
            if (ImGui.Button(n.Path[i].Item1.ToString() + "##navpath"))
            {
                int index = i;
                remove = () =>
                {
                    // no need for ArrayRemoveCommand because we're not dealing with selectables
                    (uint, NavNodePathTypeFlags)[] result = WmeUtils.RemoveAt(n.Path, index);
                    cmd.Add(new PropChangeCommand<(uint, NavNodePathTypeFlags)[]>(val => n.Path = val, n.Path, result), false);
                    propChanged = true;
                };
            }
            if (i % BUTTONS_PER_LINE != BUTTONS_PER_LINE - 1 && i != n.Path.Length - 1) ImGui.SameLine();
        }
        if (remove is not null) remove();

        ImGui.SetNextItemWidth(95);
        if (ImGui.BeginCombo("##addnavpath", "Add id to path", ImGuiComboFlags.NoArrowButton))
        {
            foreach (NavNode node in EnumerateNavNodes(ld).Where(nav => !n.Path.Select(p => p.Item1).Contains(nav.NavID)).OrderBy(n => n.NavID))
            {
                if (node.NavID != n.NavID && ImGui.Selectable($"{node.NavID}###pathselect{node.GetHashCode()}"))
                {
                    // no need for ArrayAddCommand because we're not dealing with selectables
                    cmd.Add(new PropChangeCommand<(uint, NavNodePathTypeFlags)[]>(val => n.Path = val, n.Path, [.. n.Path, (node.NavID, node.Type switch {
                        NavNodeTypeEnum.A => NavNodePathTypeFlags.A,
                        NavNodeTypeEnum.L => NavNodePathTypeFlags.L,
                        NavNodeTypeEnum.G => NavNodePathTypeFlags.G,
                        NavNodeTypeEnum.T => NavNodePathTypeFlags.T,
                        NavNodeTypeEnum.S => NavNodePathTypeFlags.S,
                        _ => 0,
                    })]), false);
                }
            }
            ImGui.EndCombo();
        }
        ImGui.Separator();

        propChanged |= ImGuiExt.DragDoubleHistory("X", n.X, val => n.X = val, cmd);
        propChanged |= ImGuiExt.DragDoubleHistory("Y", n.Y, val => n.Y = val, cmd);
        return propChanged;
    }

    public static string NavTypeToString(NavNodeTypeEnum t) => t switch
    {
        not NavNodeTypeEnum._ => t.ToString(),
        _ => "None",
    };

    public static NavNodeTypeEnum ParseNavTypeString(string s) => s switch
    {
        "None" => NavNodeTypeEnum._,
        _ => Enum.Parse<NavNodeTypeEnum>(s),
    };

    private static bool RenameNavID(NavNode toRename, uint newID, LevelDesc ld)
    {
        if (NavIDExists(newID, ld)) return false;

        uint oldID = toRename.NavID;
        toRename.NavID = newID;

        foreach (NavNode node in EnumerateNavNodes(ld))
        {
            for (int i = 0; i < node.Path.Length; i++)
            {
                (uint id, NavNodePathTypeFlags type) = node.Path[i];
                if (id == oldID)
                    node.Path[i] = (newID, type);
            }
        }

        return true;
    }

    private static IEnumerable<NavNode> EnumerateNavNodes(LevelDesc ld)
    {
        foreach (NavNode node in ld.NavNodes)
        {
            yield return node;
        }

        foreach (DynamicNavNode dynamic in ld.DynamicNavNodes)
        {
            foreach (NavNode node in dynamic.Children)
            {
                yield return node;
            }
        }
    }

    private static bool NavIDExists(uint id, LevelDesc ld) =>
        EnumerateNavNodes(ld).Any(n => n.NavID == id);

    public static NavNode DefaultNavNode(double posX, double posY, LevelDesc desc) => new()
    {
        X = posX,
        Y = posY,
        NavID = EnumerateNavNodes(desc).Select(n => n.NavID + 1).DefaultIfEmpty(0u).Max(),
        Path = [],
        Type = NavNodeTypeEnum.A
    };

}