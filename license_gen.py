#!/usr/bin/env python3
import sys
import json
import argparse

def generate(user_id: str, direction: str = '-', shift: int = 2) -> str:
    first8 = "12345678"
    if direction == '-':
        coded = first8[-shift:] + first8[:-shift]
    else:
        coded = first8[shift:] + first8[:shift]
    return coded + direction + str(shift) + user_id

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Generar codigo de licencia para La Nieve")
    parser.add_argument("user_id", help="ID de 4 caracteres")
    parser.add_argument("-d", "--direction", choices=['+', '-'], default='-', help="Direccion del cifrado")
    parser.add_argument("-s", "--shift", type=int, choices=range(1, 8), default=2, help="Posiciones a rotar (1-7)")
    args = parser.parse_args()
    if len(args.user_id) != 4:
        print(json.dumps({"error": "user_id debe tener exactamente 4 caracteres"}))
        sys.exit(1)
    print(generate(args.user_id, args.direction, args.shift))
