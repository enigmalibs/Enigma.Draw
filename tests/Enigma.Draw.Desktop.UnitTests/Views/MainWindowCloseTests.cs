using System;
using System.Collections.Generic;
using Avalonia.Threading;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// Closing the window with unsaved changes.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MainWindowCloseTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AQuestionThatFails_IsReportedAtOnce_AndTheNextCloseAsksAgain()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            MainWindowViewModel model = host.Services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = model;
            model.Workspace.NewCommand.Execute(null);
            DocumentTabViewModel tab = model.Workspace.ActiveTab!;
            tab.Session.Editor.AddShape(new GeometricShape { Id = "a" });
            window.Show();
            bool closed = false;
            window.Closed += (_, _) => closed = true;

            List<Exception> reported = [];
            void OnUnhandled(object? sender, DispatcherUnhandledExceptionEventArgs e)
            {
                reported.Add(e.Exception);
                e.Handled = true;
            }

            Dispatcher.UIThread.UnhandledException += OnUnhandled;

            try
            {
                // The dialogs have no host yet, so asking about the changes throws.
                window.Close();
                await UiWait.SettleAsync();

                Assert.IsType<InvalidOperationException>(Assert.Single(reported));
                Assert.False(closed);
                Assert.True(tab.IsDirty);

                App.RegisterHosts(host.Services, window);
                window.Close();
                await UiWait.UntilAsync(() => window.HostDialog.IsOpen, "the window asks about the changes");
                Assert.False(closed);
            }
            finally
            {
                Dispatcher.UIThread.UnhandledException -= OnUnhandled;
            }

            window.HostDialog.IsOpen = false;
            await UiWait.SettleAsync();
            tab.Session.Editor.MarkSaved();
            window.Close();
            Assert.True(closed);
        });
    }
}
