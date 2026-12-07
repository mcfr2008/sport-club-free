// The revenue chart of the reports page: ApexCharts, as Tabler's charts.html draws its bar charts
// (fontFamily inherit, no toolbar, dashed grid, the primary colour). The page loads
// lib/apexcharts (window.ApexCharts) and its stylesheet itself: the library's own <style> would be
// blocked by the CSP, so injectStyleSheet is off. A chart drawn again replaces the one before.
let chart;

// rows: [{ label, value, tip }]: a column a day, the tooltip saying the whole day.
export function drawRevenueChart(container, rows, { format, label }) {
  chart?.destroy();
  container.setAttribute('aria-label', label);
  chart = new window.ApexCharts(container, {
    chart: {
      type: 'bar', fontFamily: 'inherit', height: 240, parentHeightOffset: 0, toolbar: { show: false }, animations: { enabled: false },
      injectStyleSheet: false,
    },
    plotOptions: { bar: { columnWidth: '50%', borderRadius: 2 } },
    dataLabels: { enabled: false },
    series: [{ name: label, data: rows.map((row) => row.value) }],
    grid: { padding: { top: -20, right: 0, left: -4, bottom: -4 }, strokeDashArray: 4 },
    xaxis: {
      categories: rows.map((row) => row.label), labels: { padding: 0, hideOverlappingLabels: true, rotate: 0 }, tooltip: { enabled: false },
      axisBorder: { show: false }, tickAmount: Math.min(rows.length, 12),
    },
    yaxis: { labels: { padding: 4, formatter: format } },
    tooltip: { custom: ({ dataPointIndex }) => `<div class="apexcharts-tooltip-title">${rows[dataPointIndex].tip}</div>` },
    colors: ['var(--tblr-primary)'],
    legend: { show: false },
  });
  chart.render();
}
