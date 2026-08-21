import { Component, ElementRef, effect, input, viewChild } from '@angular/core';
import * as d3 from 'd3';
import { ArtistDto } from '../../../shared/models/music.models';

interface GraphNode extends d3.SimulationNodeDatum {
  id: string;
  label: string;
  kind: 'artist' | 'band';
}

interface GraphLink {
  source: string;
  target: string;
}

@Component({
  selector: 'app-graph-visualization-presenter',
  standalone: true,
  template: `
    <div class="flex justify-center py-4">
      <svg #svgContainer [attr.width]="width" [attr.height]="height" class="rounded border border-gray-200 bg-white"></svg>
    </div>
  `,
})
export class GraphVisualizationPresenterComponent {
  artist = input<ArtistDto | null>(null);

  protected readonly width = 720;
  protected readonly height = 480;

  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('svgContainer');

  constructor() {
    effect(() => {
      const artist = this.artist();
      const svgElement = this.svgRef()?.nativeElement;
      if (!svgElement) {
        return;
      }

      this.render(svgElement, artist);
    });
  }

  private render(svgElement: SVGSVGElement, artist: ArtistDto | null): void {
    const svg = d3.select(svgElement);
    svg.selectAll('*').remove();

    if (!artist) {
      return;
    }

    const nodes: GraphNode[] = [
      { id: artist.mbId, label: artist.name, kind: 'artist' },
      ...artist.bands.map((band) => ({ id: band.mbId, label: band.name, kind: 'band' as const })),
    ];
    const links: GraphLink[] = artist.bands.map((band) => ({ source: artist.mbId, target: band.mbId }));

    const simulation = d3
      .forceSimulation(nodes)
      .force(
        'link',
        d3
          .forceLink<GraphNode, d3.SimulationLinkDatum<GraphNode>>(links as d3.SimulationLinkDatum<GraphNode>[])
          .id((node) => node.id)
          .distance(120),
      )
      .force('charge', d3.forceManyBody().strength(-260))
      .force('center', d3.forceCenter(this.width / 2, this.height / 2))
      .force('collide', d3.forceCollide(40));

    const link = svg
      .append('g')
      .attr('stroke', '#cbd5e1')
      .attr('stroke-width', 1.5)
      .selectAll('line')
      .data(links)
      .join('line');

    const node = svg
      .append('g')
      .selectAll<SVGGElement, GraphNode>('g')
      .data(nodes)
      .join('g')
      .call(
        d3
          .drag<SVGGElement, GraphNode>()
          .on('start', (event, d) => {
            if (!event.active) simulation.alphaTarget(0.3).restart();
            d.fx = d.x;
            d.fy = d.y;
          })
          .on('drag', (event, d) => {
            d.fx = event.x;
            d.fy = event.y;
          })
          .on('end', (event, d) => {
            if (!event.active) simulation.alphaTarget(0);
            d.fx = null;
            d.fy = null;
          }),
      );

    node
      .append('circle')
      .attr('r', (d) => (d.kind === 'artist' ? 22 : 14))
      .attr('fill', (d) => (d.kind === 'artist' ? '#4f46e5' : '#10b981'));

    node
      .append('text')
      .text((d) => d.label)
      .attr('font-size', 11)
      .attr('text-anchor', 'middle')
      .attr('dy', (d) => (d.kind === 'artist' ? 36 : 26))
      .attr('fill', '#374151');

    const asNode = (value: string | GraphNode): GraphNode => value as unknown as GraphNode;

    simulation.on('tick', () => {
      link
        .attr('x1', (d) => asNode(d.source).x!)
        .attr('y1', (d) => asNode(d.source).y!)
        .attr('x2', (d) => asNode(d.target).x!)
        .attr('y2', (d) => asNode(d.target).y!);

      node.attr('transform', (d) => `translate(${d.x}, ${d.y})`);
    });
  }
}
