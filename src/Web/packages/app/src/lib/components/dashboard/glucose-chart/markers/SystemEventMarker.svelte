<script lang="ts">
  import { Group } from "layerchart";
  import { SystemEventIcon } from "$lib/components/icons";
  import { SystemEventType } from "$lib/api";
  import { onMount } from "svelte";

  interface Props {
    xPos: number;
    yPos: number;
    eventType?: SystemEventType;
    color: string;
    metadata?: Record<string, unknown>;
    description?: string;
  }

  let { xPos, yPos, eventType, color, metadata, description }: Props = $props();
  
  let tooltipElement: HTMLElement | null = null;
  let showTooltip = false;
  let tooltipContent = '';
  
  onMount(() => {
    // Erstelle den Tooltip-Inhalt aus den Metadaten
    if (metadata) {
      const details = [];
      for (const [key, value] of Object.entries(metadata)) {
        if (value !== null && value !== undefined) {
          details.push(`${key}: ${value}`);
        }
      }
      
      if (details.length > 0) {
        tooltipContent = details.join('\n');
      }
    }
    
    if (description) {
      tooltipContent = `${description}\n${tooltipContent}`;
    }
    
    // Füge den Tooltip hinzu
    const element = document.getElementById(`system-event-marker-${xPos}-${yPos}`);
    if (element && tooltipContent) {
      element.setAttribute('title', tooltipContent);
    }
  });
</script>

<Group 
  x={xPos} 
  y={yPos}
  id={`system-event-marker-${xPos}-${yPos}`}
  class="cursor-pointer"
>
  <!-- Icon using foreignObject to embed Lucide component -->
  <foreignObject x="-8" y="-8" width="16" height="16">
    <div class="flex items-center justify-center w-full h-full">
      <SystemEventIcon {eventType} size={16} {color} />
    </div>
  </foreignObject>
</Group>
