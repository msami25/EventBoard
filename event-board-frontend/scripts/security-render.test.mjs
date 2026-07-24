import assert from 'node:assert/strict';
import test from 'node:test';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { MemoryRouter } from 'react-router-dom';
import { createServer } from 'vite';

test('user-generated event content renders as escaped text', async (context) => {
    const vite = await createServer({
        appType: 'custom',
        server: { middlewareMode: true }
    });
    context.after(() => vite.close());

    const { default: DashboardEventCard } = await vite.ssrLoadModule(
        '/src/components/DashboardEventCard.jsx'
    );
    const payload = '<script>alert("xss")</script><img src=x onerror=alert(1)>';
    const html = renderToStaticMarkup(
        React.createElement(
            MemoryRouter,
            null,
            React.createElement(DashboardEventCard, {
                event: {
                    eventId: 1,
                    title: payload,
                    description: payload,
                    location: payload,
                    category: payload,
                    date: '2030-01-01T00:00:00Z'
                }
            })
        )
    );

    assert.doesNotMatch(html, /<script/i);
    assert.doesNotMatch(html, /<img src=x/i);
    assert.match(html, /&lt;script&gt;/);
    assert.match(html, /&lt;img src=x onerror=alert\(1\)&gt;/);
});
