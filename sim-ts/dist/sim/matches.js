export function findMatches(b, size) {
    const groups = [];
    // horizontals
    for (let y = 0; y < size.h; y++) {
        let x = 0;
        while (x < size.w) {
            const color = b[y][x].color;
            if (color < 0) {
                x++;
                continue;
            }
            let x2 = x + 1;
            while (x2 < size.w && b[y][x2].color === color)
                x2++;
            const len = x2 - x;
            if (len >= 3)
                groups.push({ horizontal: true, cells: Array.from({ length: len }, (_, i) => ({ x: x + i, y })) });
            x = x2;
        }
    }
    // verticals
    for (let x = 0; x < size.w; x++) {
        let y = 0;
        while (y < size.h) {
            const color = b[y][x].color;
            if (color < 0) {
                y++;
                continue;
            }
            let y2 = y + 1;
            while (y2 < size.h && b[y2][x].color === color)
                y2++;
            const len = y2 - y;
            if (len >= 3)
                groups.push({ vertical: true, cells: Array.from({ length: len }, (_, i) => ({ x, y: y + i })) });
            y = y2;
        }
    }
    return mergeLT(groups);
}
function mergeLT(groups) {
    // Simplified: return as is; intersections handled in markSpecials
    return groups;
}
