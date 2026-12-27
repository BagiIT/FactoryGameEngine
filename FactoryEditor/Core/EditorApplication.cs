using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Backends;
using Brutal.Numerics;
using Brutal.OpenGlApi;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class EditorApplication
{
    private readonly EditorContext _context = new();

    private readonly List<IEditorPanel> _panels =
    [
        new PrefabBrowserPanel(),
        new DefinitionsPanel(),
        new InspectorPanel()
    ];
    
    private bool _resetLayout;

    public void Run(string? initialFolder)
    {
        using var window = new Window(
            1280,
            760,
            "Factory Editor");

        var handle = window.Handle;

        var gui = ImGui.CreateContext();

        try
        {
            var io = ImGui.GetIO();

            io.ConfigFlags |=
                ImGuiConfigFlags.DockingEnable |
                ImGuiConfigFlags.NavEnableKeyboard;

            using var glfw = new GlfwBackend(
                handle,
                GlfwBackend.ClientApi.OpenGL);

            using var gl = new OpenGlBackend();

            if (initialFolder != null)
            {
                _context.Execute(() =>
                    _context.Open(initialFolder));
            }

            bool quit = false;
            while (!quit)
            {
                window.PollEvents();
                if (window.ShouldClose)
                {
                    handle.ShouldClose = false;
                    
                    _context.Execute(() =>
                        _context.Close(()=>quit = true));

                    if (quit)
                        break;
                }

                if (window.FramebufferWidth <= 0 ||
                    window.FramebufferHeight <= 0)
                {
                    Thread.Sleep(20);
                    continue;
                }

                glfw.NewFrame();

                gl.NewFrame();

                ImGui.NewFrame();

                ImString.SharedStorage.Reset();

                DrawMenu();

                DrawPanels();
                
                _context.DrawDialogs();

                ImGui.Render();

                OpenGl.Viewport(
                    0,
                    0,
                    window.FramebufferWidth,
                    window.FramebufferHeight);

                OpenGl.ClearColor(
                    new float4(
                        0.08f,
                        0.09f,
                        0.11f,
                        1f));

                OpenGl.Clear(GlClearBit.Color);

                gl.RenderDrawData(
                    ImGui.GetDrawData());

                window.SwapBuffers();
            }
        }
        finally
        {
            ImGui.DestroyContext(gui);
        }
    }

    private void DrawMenu()
    {
        if (!ImGui.BeginMainMenuBar())
            return;

        if (ImGui.BeginMenu("File"u8))
        {
            if (ImGui.MenuItem("Open Project"u8))
            {
                _context.Execute(() =>
                    _context.Open());
            }

            if (_context.Project != null)
            {
                if (ImGui.MenuItem("Close Project"u8))
                {
                    _context.Execute(() =>
                        _context.Close());
                }

                if (_context.Selected != null &&
                    ImGui.MenuItem("Save"u8))
                {
                    _context.Execute(_context.Save);
                }

                if (_context.Project != null &&
                    ImGui.MenuItem("Save All"u8))
                {
                    _context.Execute(_context.SaveAll);
                }
            }

            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu("Window"u8))
        {
            foreach (var panel in _panels)
            {
                if (ImGui.MenuItem(panel.Title))
                {
                    panel.Visible = !panel.Visible;
                }
            }

            if (ImGui.MenuItem("Reset Layout"u8))
            {
                _resetLayout = true;

                foreach (var panel in _panels)
                {
                    panel.Visible = true;
                }
            }

            ImGui.EndMenu();
        }

        ImGui.Text(
            $"    {_context.Project?.Name ?? "Factory Editor"}" +
            $"    /    {_context.Status}");

        ImGui.EndMainMenuBar();
    }

    private void DrawPanels()
    {
        var viewport = ImGui.GetMainViewport();

        ImGuiID dockSpaceId = ImGui.GetID("FactoryEditorDock"u8);

        if (_resetLayout || ImGui.Internal.DockBuilderGetNode(dockSpaceId).IsNull())
        {
            BuildDefaultLayout(dockSpaceId, viewport.WorkSize);
            _resetLayout = false;
        }

        ImGui.DockSpaceOverViewport(dockSpaceId, viewport, ImGuiDockNodeFlags.NoUndocking);

        foreach (var panel in _panels)
        {
            if (!panel.Visible)
                continue;

            if (ImGui.Begin(panel.Title))
            {
                panel.Draw(_context);
            }

            ImGui.End();
        }

        _resetLayout = false;
    }

    private void BuildDefaultLayout(ImGuiID dockSpaceId, float2 size)
    {
        ImGui.Internal.DockBuilderRemoveNode(dockSpaceId);

        ImGui.Internal.DockBuilderAddNode(dockSpaceId,
            (ImGuiDockNodeFlags)Brutal.ImGuiApi.Internal.ImGuiDockNodeFlagsPrivate.DockSpace);
        
        ImGui.Internal.DockBuilderSetNodeSize(dockSpaceId,size);

        ImGui.Internal.DockBuilderSplitNode(dockSpaceId, ImGuiDir.Left, 0.55f, out var left, out var right);
        
        ImGui.Internal.DockBuilderDockWindow("Prefabs"u8, left);
        ImGui.Internal.DockBuilderDockWindow( "Definitions"u8, left);
        ImGui.Internal.DockBuilderDockWindow("Inspector"u8, right);
        
        ImGui.Internal.DockBuilderFinish(dockSpaceId);

    }
}