// Thin Chart.js wrapper driven from Blazor (C#) via JS interop.
window.qsCharts = (function () {
    const charts = new Map();

    function palette() {
        const css = getComputedStyle(document.documentElement);
        return {
            text: css.getPropertyValue('--text-muted').trim() || '#555',
            grid: css.getPropertyValue('--grid').trim() || '#e5e7eb',
        };
    }

    // spec: { type, datasets:[{label,data:[{x,y}],color,stepped,showLine,fill}], xLabel, yLabel, refLine?:{y,label} }
    function render(canvasId, spec) {
        destroy(canvasId);
        const canvas = document.getElementById(canvasId);
        if (!canvas || !window.Chart) return;
        const p = palette();
        const many = spec.datasets.some(d => d.data.length > 400);

        const datasets = spec.datasets.map(d => ({
            label: d.label,
            data: d.data,
            borderColor: d.color,
            backgroundColor: d.fill ? d.color + '33' : d.color,
            fill: !!d.fill,
            stepped: d.stepped ? 'before' : false,
            showLine: d.showLine !== false,
            borderWidth: 1.6,
            pointRadius: many || d.stepped ? 0 : 2.5,
            pointHoverRadius: 4,
            tension: 0,
        }));

        if (spec.refLine && spec.datasets.length && spec.datasets[0].data.length) {
            const xs = spec.datasets[0].data.map(pt => pt.x);
            datasets.push({
                label: spec.refLine.label,
                data: [{ x: Math.min(...xs), y: spec.refLine.y }, { x: Math.max(...xs), y: spec.refLine.y }],
                borderColor: '#ef4444',
                borderDash: [6, 4],
                borderWidth: 1.4,
                pointRadius: 0,
                showLine: true,
                fill: false,
            });
        }

        const chart = new Chart(canvas, {
            type: 'scatter',
            data: { datasets },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: false,
                parsing: false,
                normalized: true,
                interaction: { mode: 'nearest', intersect: false },
                plugins: {
                    legend: { labels: { color: p.text, boxWidth: 12 } },
                    tooltip: {
                        callbacks: {
                            label: ctx => `${ctx.dataset.label}: (${(+ctx.parsed.x).toFixed(3)}, ${(+ctx.parsed.y).toFixed(3)})`,
                        },
                    },
                },
                scales: {
                    x: {
                        type: 'linear',
                        title: { display: true, text: spec.xLabel, color: p.text },
                        ticks: { color: p.text },
                        grid: { color: p.grid },
                    },
                    y: {
                        beginAtZero: true,
                        title: { display: true, text: spec.yLabel, color: p.text },
                        ticks: { color: p.text, precision: spec.integerY ? 0 : undefined },
                        grid: { color: p.grid },
                    },
                },
            },
        });
        charts.set(canvasId, chart);
    }

    function destroy(canvasId) {
        const c = charts.get(canvasId);
        if (c) { c.destroy(); charts.delete(canvasId); }
    }

    return { render, destroy };
})();
