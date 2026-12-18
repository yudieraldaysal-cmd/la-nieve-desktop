#!/usr/bin/env python3
import sys
import json

def next_code(code: str) -> dict:
    if len(code) != 14:
        return {"error": "Longitud debe ser 14 caracteres"}

    first8 = code[:8]
    direction = code[8]
    shift = code[9]
    user_id = code[10:]

    if direction not in ('+', '-'):
        return {"error": "Posicion 9 debe ser + o -"}

    if not shift.isdigit():
        return {"error": "Posicion 10 debe ser un digito"}

    shift_n = int(shift)
    if shift_n < 1 or shift_n > 7:
        return {"error": "Posicion 10 debe ser digito 1-7"}

    if direction == '-':
        next8 = first8[-shift_n:] + first8[:-shift_n]
    else:
        next8 = first8[shift_n:] + first8[:shift_n]

    return {"next": next8 + direction + str(shift_n) + user_id, "user_id": user_id}

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(json.dumps({"error": "Argumento requerido: codigo"}))
        sys.exit(1)
    result = next_code(sys.argv[1])
    print(json.dumps(result, ensure_ascii=False))
