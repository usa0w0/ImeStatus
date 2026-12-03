// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace ImeStatus;

public partial class ImeStatusCommandsProvider : CommandProvider
{
    private const string ProviderId = "com.usa0w0.imestatus";
    private const string DockBandId = ProviderId + ".dock";

    private readonly ICommandItem[] _commands;
    private readonly ImeDockItem _imeDockItem = new(DockBandId);
    private readonly ICommandItem[] _dockBands;
    private readonly SettingsManager _settingsManager = new();

    public ImeStatusCommandsProvider()
    {
        Id = ProviderId;
        DisplayName = "IME Status";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        _dockBands = [new WrappedDockItem([_imeDockItem], DockBandId, DisplayName) { Icon = Icon }];
        _commands = [
            new CommandItem(new ImeStatusPage())
            {
                Title = DisplayName,
                MoreCommands = [new CommandContextItem(_settingsManager.Settings.SettingsPage)],
            },
        ];

        Settings = _settingsManager.Settings;
    }

    public override ICommandItem[] TopLevelCommands()
    {
        return _commands;
    }

    public override ICommandItem[]? GetDockBands()
    {
        return _dockBands;
    }

    public override void Dispose()
    {
        _imeDockItem.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
