let _id = 0;
const nextId = () => (++_id);
export function fillHoles(b, size, colors, rng) {
    for (let x = 0; x < size.w; x++) {
        for (let y = 0; y < size.h; y++) {
            if (b[y][x].id === -1) {
                b[y][x] = { id: nextId(), color: rng.color(colors), special: 0 /* Special.None */ };
            }
        }
    }
}
