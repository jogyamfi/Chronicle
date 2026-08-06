// Renders the words-per-day bar chart on the writing statistics page.
(function () {
    'use strict';

    if (!window.Chart) {
        return;
    }

    var canvas = document.getElementById('wordsPerDayChart');
    if (!canvas) {
        return;
    }

    var labels, values;
    try {
        labels = JSON.parse(canvas.getAttribute('data-labels') || '[]');
        values = JSON.parse(canvas.getAttribute('data-values') || '[]');
    } catch (e) {
        return;
    }

    var styles = getComputedStyle(document.body);
    var accent = styles.getPropertyValue('--bs-primary').trim() || '#0d6efd';
    var gridColor = styles.getPropertyValue('--bs-border-color').trim() || 'rgba(0,0,0,.1)';
    var textColor = styles.getPropertyValue('--bs-secondary-color').trim() || '#6c757d';

    new Chart(canvas, {
        type: 'bar',
        data: {
            labels: labels,
            datasets: [{
                label: 'Words written',
                data: values,
                backgroundColor: accent,
                borderRadius: 3,
                maxBarThickness: 28
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                legend: { display: false }
            },
            scales: {
                x: {
                    grid: { display: false },
                    ticks: { color: textColor, maxRotation: 0, autoSkip: true, maxTicksLimit: 12 }
                },
                y: {
                    beginAtZero: true,
                    grid: { color: gridColor },
                    ticks: { color: textColor, precision: 0 }
                }
            }
        }
    });
})();
