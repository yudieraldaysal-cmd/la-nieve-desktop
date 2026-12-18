#!/usr/bin/env python3
import sys
import json

def verify(code: str) -> dict:
    if len(code) != 14:
        return {"valid": False, "error": "Longitud debe ser 14 caracteres"}

    first8 = code[:8]
    direction = code[8]
    shift = code[9]
    user_id = code[10:]

    if direction not in ('+', '-'):
        return {"valid": False, "error": "Posicion 9 debe ser + o -"}

    if not shift.isdigit():
        return {"valid": False, "error": "Posicion 10 debe ser un digito"}

    shift_n = int(shift)
    if shift_n < 1 or shift_n > 7:
        return {"valid": False, "error": "Posicion 10 debe ser digito 1-7"}

    if len(user_id) != 4:
        return {"valid": False, "error": "ID de usuario debe tener 4 caracteres"}

    if sorted(first8) != list("12345678"):
        return {"valid": False, "error": "Los primeros 8 caracteres deben ser digitos 1-8 sin repetir"}

    return {"valid": True, "user_id": user_id}

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(json.dumps({"valid": False, "error": "Argumento requerido: codigo"}))
        sys.exit(1)
    result = verify(sys.argv[1])
    print(json.dumps(result, ensure_ascii=False))
