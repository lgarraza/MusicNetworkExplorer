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
  template: `<svg #svgContainer viewBox="0 0 720 480" class="h-full min-h-[380px] w-full"></svg>`,
})
export class GraphVisualizationPresenterComponent {
  artist = input<ArtistDto | null>(null);

  private readonly width = 720;
  private readonly height = 480;

  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('svgContainer');
  private lastTopologyKey: string | null = null;

  constructor() {
    effect(() => {
      const artist = this.artist();
      const svgElement = this.svgRef()?.nativeElement;
      if (!svgElement) {
        return;
      }

      const topologyKey = this.getTopologyKey(artist);
      if (topologyKey === this.lastTopologyKey) {
        return;
      }
      this.lastTopologyKey = topologyKey;

      this.render(svgElement, artist);
    });
  }

  private getTopologyKey(artist: ArtistDto | null): string {
    if (!artist) {
      return '';
    }

    const bandIds = artist.bands
      .map((band) => band.mbId)
      .sort()
      .join(',');
    return `${artist.mbId}:${bandIds}`;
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
      .force('collide', d3.forceCollide(44));

    const link = svg
      .append('g')
      .attr('stroke', '#3d3d52')
      .attr('stroke-width', 1.5)
      .selectAll('line')
      .data(links)
      .join('line');

    const node = svg
      .append('g')
      .selectAll<SVGGElement, GraphNode>('g')
      .data(nodes)
      .join('g')
      .style('cursor', 'pointer')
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
      )
      .on('mouseenter', function () {
        d3.select(this).select('circle').style('filter', 'brightness(1.25) drop-shadow(0 0 8px rgba(124,92,255,0.5))');
      })
      .on('mouseleave', function () {
        d3.select(this).select('circle').style('filter', null);
      });

    node
      .append('circle')
      .attr('r', (d) => (d.kind === 'artist' ? 30 : 20))
      .attr('fill', (d) => (d.kind === 'artist' ? '#7c5cff' : '#22c55e'))
      .attr('stroke', (d) => (d.kind === 'artist' ? '#9578ff' : '#4ade80'))
      .attr('stroke-width', 2)
      .style('transition', 'filter 0.2s');

    node
      .append('text')
      .text((d) => d.label)
      .attr('font-size', 12)
      .attr('font-family', 'Inter, sans-serif')
      .attr('text-anchor', 'middle')
      .attr('dy', (d) => (d.kind === 'artist' ? 48 : 36))
      .attr('fill', '#f0f0f5')
      .attr('stroke', '#0a0a0f')
      .attr('stroke-width', 3)
      .attr('paint-order', 'stroke');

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
