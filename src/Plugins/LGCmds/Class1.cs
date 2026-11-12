using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;

namespace LGCmds;

[ApiVersion(2, 1)]
public class Class1 : TerrariaPlugin
{
    public override string Name => "LGCmds";
    public override string Author => "Pizza";
    public override string Description => "Adds event management, player healing, utility, flight, and Journey Mode research batch commands.";
    public override Version Version => new Version(1, 0, 0);

    private Dictionary<int, Point> _pos1 = new();
    private Dictionary<int, Point> _pos2 = new();
    private HashSet<int> _flyingPlayers = new();

    public Class1(Main game) : base(game) { }

    public override void Initialize()
    {
        // 1. Command to start invasions
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            InvasionCommand,
            "invasion", "startinvasion"
        ));

        // 2. Command to start/stop a Blood Moon
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            BloodMoonCommand,
            "bloodmoon", "bm"
        ));

        // 3. Command to start a Solar Eclipse
        Commands.ChatCommands.Add(new Command(
            "customplugin.events",
            EclipseCommand,
            "eclipse", "solareclipse"
        ));

        // 4. Command to heal self or another player
        Commands.ChatCommands.Add(new Command(
            "customplugin.heal",
            HealCommand,
            "heal", "hp"
        ));

        // 5. Command to launch a player high into the air
        Commands.ChatCommands.Add(new Command(
            "customplugin.fun",
            LaunchCommand,
            "launch", "rocket"
        ));

        // 6. Journey Mode batch research command
        Commands.ChatCommands.Add(new Command(
            "lgcmds.research",
            ResearchBatchCommand,
            "research"
        ));

        // 6b. Flight command
        Commands.ChatCommands.Add(new Command(
            "lgcmds.fly",
            FlyCommand,
            "fly"
        ));

        // Register the update hook to maintain flight physics
        ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);

        // 7. WorldEdit Lite Commands
        Commands.ChatCommands.Add(new Command("customplugin.admin", Pos1Command, "pos1"));
        Commands.ChatCommands.Add(new Command("customplugin.admin", Pos2Command, "pos2"));
        Commands.ChatCommands.Add(new Command("customplugin.admin", SetCommand, "set"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
        }
        base.Dispose(disposing);
    }

    #region Command Handlers

    private void InvasionCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count == 0)
        {
            player.SendErrorMessage("Syntax: /invasion <goblin | pirate | martian | frost | pumpkin>");
            return;
        }

        string choice = args.Parameters[0].ToLower();

        switch (choice)
        {
            case "goblin":
                Main.StartInvasion(1);
                TSPlayer.All.SendMessage("A Goblin Army is approaching!", Color.Purple);
                break;

            case "frost":
                Main.StartInvasion(2);
                TSPlayer.All.SendMessage("The Frost Legion has arrived!", Color.LightBlue);
                break;

            case "pirate":
                Main.StartInvasion(3);
                TSPlayer.All.SendMessage("Pirates are invading!", Color.Gold);
                break;

            case "martian":
                Main.StartInvasion(4);
                TSPlayer.All.SendMessage("Martians are invading!", Color.LimeGreen);
                break;

            case "pumpkin":
                Main.startPumpkinMoon();
                TSPlayer.All.SendMessage("The Pumpkin Moon is rising...", Color.Orange);
                break;

            default:
                player.SendErrorMessage("Invalid invasion! Options: goblin, pirate, martian, frost, pumpkin");
                break;
        }
    }

    private void BloodMoonCommand(CommandArgs args)
    {
        if (!Main.dayTime)
        {
            Main.bloodMoon = !Main.bloodMoon;
            TSPlayer.All.SendData(PacketTypes.WorldInfo);

            if (Main.bloodMoon)
            {
                TSPlayer.All.SendMessage("The Blood Moon is rising...", Color.Red);
            }
            else
            {
                TSPlayer.All.SendSuccessMessage("The Blood Moon has ended.");
            }
        }
        else
        {
            Main.dayTime = false;
            Main.time = 0;
            Main.bloodMoon = true;

            TSPlayer.All.SendData(PacketTypes.WorldInfo);
            TSPlayer.All.SendMessage("Night falls... The Blood Moon is rising!", Color.Red);
        }
    }

    private void EclipseCommand(CommandArgs args)
    {
        if (Main.dayTime)
        {
            Main.eclipse = !Main.eclipse;
            TSPlayer.All.SendData(PacketTypes.WorldInfo);

            if (Main.eclipse)
            {
                TSPlayer.All.SendMessage("A solar eclipse is happening!", Color.Orange);
            }
            else
            {
                TSPlayer.All.SendSuccessMessage("The solar eclipse has ended.");
            }
        }
        else
        {
            Main.dayTime = true;
            Main.time = 0;
            Main.eclipse = true;

            TSPlayer.All.SendData(PacketTypes.WorldInfo);
            TSPlayer.All.SendMessage("Day breaks... A solar eclipse is happening!", Color.Orange);
        }
    }

    private void HealCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count > 0)
        {
            string targetName = string.Join(" ", args.Parameters);
            List<TSPlayer> found = TSPlayer.FindByNameOrID(targetName);

            if (found.Count == 0)
            {
                player.SendErrorMessage("Player not found.");
                return;
            }
            if (found.Count > 1)
            {
                player.SendErrorMessage("Multiple players found matching that name.");
                return;
            }

            TSPlayer target = found[0];
            target.Heal(target.TPlayer.statLifeMax2);
            target.SendSuccessMessage($"You were healed by {player.Name}!");
            player.SendSuccessMessage($"Healed {target.Name}.");
        }
        else
        {
            if (!player.RealPlayer)
            {
                player.SendErrorMessage("Console must specify a player target.");
                return;
            }

            player.Heal(player.TPlayer.statLifeMax2);
            player.SendSuccessMessage("You have been fully healed!");
        }
    }

    private void LaunchCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (args.Parameters.Count == 0)
        {
            player.SendErrorMessage("Syntax: /launch <player>");
            return;
        }

        string targetName = string.Join(" ", args.Parameters);
        List<TSPlayer> found = TSPlayer.FindByNameOrID(targetName);

        if (found.Count == 0)
        {
            player.SendErrorMessage("Player not found.");
            return;
        }

        TSPlayer target = found[0];

        target.TPlayer.velocity = new Vector2(0, -25f);
        TSPlayer.All.SendData(PacketTypes.PlayerInfo, "", target.Index);

        target.SendInfoMessage("3... 2... 1... Liftoff!");
        player.SendSuccessMessage($"Launched {target.Name} into space!");
    }

    private void Pos1Command(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        _pos1[player.Index] = new Point(player.TileX, player.TileY);
        player.SendSuccessMessage($"Position 1 set to: ({player.TileX}, {player.TileY})");
    }

    private void Pos2Command(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        _pos2[player.Index] = new Point(player.TileX, player.TileY);
        player.SendSuccessMessage($"Position 2 set to: ({player.TileX}, {player.TileY})");
    }

    private void SetCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;
        if (!player.RealPlayer) return;

        if (!_pos1.ContainsKey(player.Index) || !_pos2.ContainsKey(player.Index))
        {
            player.SendErrorMessage("You must set both positions first using /pos1 and /pos2!");
            return;
        }

        if (args.Parameters.Count == 0 || !ushort.TryParse(args.Parameters.First(), out ushort tileId))
        {
            player.SendErrorMessage("Syntax: /set <tileId>");
            return;
        }

        Point p1 = _pos1[player.Index];
        Point p2 = _pos2[player.Index];

        int minX = Math.Min(p1.X, p2.X);
        int maxX = Math.Max(p1.X, p2.X);
        int minY = Math.Min(p1.Y, p2.Y);
        int maxY = Math.Max(p1.Y, p2.Y);

        int width = (maxX - minX) + 1;
        int height = (maxY - minY) + 1;
        int totalBlocks = width * height;
        int maxAllowedBlocks = 15000;

        if (totalBlocks > maxAllowedBlocks)
        {
            player.SendErrorMessage($"Selection is too large! ({totalBlocks} blocks). Maximum allowed is {maxAllowedBlocks}.");
            return;
        }

        int changed = 0;
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (WorldGen.InWorld(x, y))
                {
                    if (Main.tile[x, y] == null)
                    {
                        Main.tile[x, y] = new Terraria.Tile();
                    }

                    Main.tile[x, y].active(true);
                    Main.tile[x, y].type = tileId;
                    changed++;
                }
            }
        }

        int squareSize = Math.Max(width, height);
        byte adjustedSize = (byte)Math.Min(squareSize, 255);

        int centerX = minX + (width / 2);
        int centerY = minY + (height / 2);

        TSPlayer.All.SendTileSquareCentered(centerX, centerY, adjustedSize);

        player.SendSuccessMessage($"Successfully filled {changed} blocks with tile ID {tileId}!");
    }

    private void ResearchBatchCommand(CommandArgs args)
    {
        TSPlayer player = args.Player;

        if (!player.RealPlayer)
        {
            player.SendErrorMessage("Console cannot use this command.");
            return;
        }

        if (Main.GameMode != 3)
        {
            player.SendErrorMessage("This world is not in Journey Mode!");
            return;
        }

        if (args.Parameters.Count == 0 || !int.TryParse(args.Parameters[0], out int page) || page < 1)
        {
            player.SendErrorMessage("Syntax: /research <pageNumber> (e.g., /research 1)");
            return;
        }

        int batchSize = 40;
        int startIndex = (page - 1) * batchSize + 1;
        int endIndex = page * batchSize;

        var sacrificesCatalog = Terraria.GameContent.Creative.CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId;
        int givenCount = 0;

        for (int itemId = startIndex; itemId <= endIndex && itemId < ItemID.Count; itemId++)
        {
            if (sacrificesCatalog.TryGetValue(itemId, out int needed) && needed > 0)
            {
                player.GiveItem(itemId, needed);
                givenCount++;
            }
        }

        if (givenCount == 0)
        {
            player.SendErrorMessage($"No valid researchable items found for page {page}. You might have reached the end of the item ID list!");
            return;
        }

        player.SendSuccessMessage($"[Batch {page}] Added {givenCount} items to your inventory. Research them, then type /research {page + 1} for the next batch!");
    }

    private void OnGameUpdate(EventArgs args)
    {
        foreach (int playerIndex in _flyingPlayers)
        {
            TSPlayer player = TShock.Players[playerIndex];
            if (player != null && player.Active && player.RealPlayer)
            {
                player.TPlayer.gravity = 0f;
                player.TPlayer.fallStart = (int)(player.TPlayer.position.Y / 16.0);
            }
        }
    }

    private void FlyCommand(CommandArgs args)
    {
        TSPlayer target = args.Player;
        bool? explicitState = null;

        // Check if parameters were passed (e.g., /fly PlayerName true)
        if (args.Parameters.Count > 0)
        {
            string possiblePlayerName = args.Parameters[0];
            // Try to find if the first parameter is a player
            List<TSPlayer> found = TSPlayer.FindByNameOrID(possiblePlayerName);

            if (found.Count == 1)
            {
                target = found[0];
                if (args.Parameters.Count > 1 && bool.TryParse(args.Parameters[1], out bool parsedVal))
                {
                    explicitState = parsedVal;
                }
            }
            else if (bool.TryParse(possiblePlayerName, out bool parsedValSelf))
            {
                // If they just typed /fly true (affecting self)
                if (!args.Player.RealPlayer)
                {
                    args.Player.SendErrorMessage("Console must specify a player target.");
                    return;
                }
                explicitState = parsedValSelf;
            }
            else
            {
                args.Player.SendErrorMessage("Player not found or invalid syntax. Usage: /fly [player] [true/false]");
                return;
            }
        }
        else
        {
            if (!args.Player.RealPlayer)
            {
                args.Player.SendErrorMessage("Console cannot use this command.");
                return;
            }
        }

        // Determine whether to enable or disable
        bool enableFly = explicitState ?? !_flyingPlayers.Contains(target.Index);

        if (enableFly)
        {
            _flyingPlayers.Add(target.Index);
            target.SendSuccessMessage("Flight mode enabled.");
            if (target.Index != args.Player.Index)
            {
                args.Player.SendSuccessMessage($"Enabled flight for {target.Name}.");
            }
        }
        else
        {
            _flyingPlayers.Remove(target.Index);
            target.SendSuccessMessage("Flight mode disabled.");
            if (target.Index != args.Player.Index)
            {
                args.Player.SendSuccessMessage($"Disabled flight for {target.Name}.");
            }
        }
    }

    #endregion
}