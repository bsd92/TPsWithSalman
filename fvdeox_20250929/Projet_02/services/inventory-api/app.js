const http = require('http');

const products = [
    { id: 1, name: 'Laptop', quantity: 50, price: 1200 },
    { id: 2, name: 'Mouse', quantity: 200, price: 25 },
    { id: 3, name: 'Keyboard', quantity: 150, price: 75 }
];

const server = http.createServer((req, res) => {
    res.setHeader('Content-Type', 'application/json');

    if (req.url === '/api/products' && req.method === 'GET') {
        res.writeHead(200);
        res.end(JSON.stringify(products));
    } else if (req.url === '/api/health' && req.method === 'GET') {
        res.writeHead(200);
        res.end(JSON.stringify({ status: 'healthy' }));
    } else {
        res.writeHead(404);
        res.end(JSON.stringify({ error: 'Not found' }));
    }
});

server.listen(3000, () => {
    console.log('API listening on port 3000');
});
