/**
 * Simple Milestone 1 Main Menu overlay controller.
 */
export class MainMenu {
  private root = document.getElementById('main-menu')!;
  private controlsPanel = document.getElementById('controls-panel')!;
  private rendererBadge = document.getElementById('renderer-badge')!;

  constructor(onPlayClicked: () => void, onOpenMapClicked: () => void) {
    document.getElementById('btn-play')!.addEventListener('click', () => {
      this.hide();
      onPlayClicked();
    });

    document.getElementById('btn-open-map-menu')!.addEventListener('click', () => {
      onOpenMapClicked();
    });

    document.getElementById('btn-controls')!.addEventListener('click', () => {
      this.controlsPanel.classList.toggle('hidden');
    });
  }

  public setRendererInfo(label: string): void {
    this.rendererBadge.textContent = label;
  }

  public show(): void {
    this.root.classList.remove('hidden');
  }

  public hide(): void {
    this.root.classList.add('hidden');
  }
}
