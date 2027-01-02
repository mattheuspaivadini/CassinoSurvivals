using Godot;

/// <summary>Base das abas do painel Sandbox. Aba nova: criar a subclasse e registrar em EnemySandboxUI.TabFactories.
/// Refresh roda ao abrir a aba; Tick roda a cada 0,15s enquanto ela está visível.</summary>
public abstract class SandboxTab
{
    public abstract string Title { get; }
    public VBoxContainer Page { get; private set; }
    protected EnemySandboxUI Ui { get; private set; }

    public void Attach(EnemySandboxUI ui, VBoxContainer page)
    {
        Ui = ui;
        Page = page;
        Build(page);
    }

    protected abstract void Build(VBoxContainer page);
    public virtual void Refresh() { }
    public virtual void Tick() { }
    public virtual bool HandleKey(Key key) => false;
    protected void SetStatus(string message) => Ui.SetStatus(message);
}
