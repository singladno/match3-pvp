export function collapse(b, size) {
    for (let x = 0; x < size.w; x++) {
        let write = size.h - 1;
        for (let y = size.h - 1; y >= 0; y--) {
            if (b[y][x].id !== -1) {
                if (y !== write) {
                    b[write][x] = b[y][x];
                }
                write--;
            }
        }
        for (let y = write; y >= 0; y--) {
            b[y][x] = { id: -1, color: -1, special: 0 /* Special.None */ };
        }
    }
}
