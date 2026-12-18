"""License code generation and verification matching the original C# LicenseService."""


def verify_code(code: str) -> tuple[bool, str | None, str | None]:
    if len(code) != 14:
        return False, "El código debe tener 14 caracteres.", None

    first8 = code[:8]
    direction = code[8]
    shift_char = code[9]
    user_id = code[10:]

    if direction not in ("+", "-"):
        return False, "Posición 9 debe ser + o -.", None

    if not shift_char.isdigit() or not (1 <= int(shift_char) <= 7):
        return False, "Posición 10 debe ser un dígito del 1 al 7.", None

    if len(user_id) != 4:
        return False, "El ID de usuario debe tener 4 caracteres.", None

    sorted_chars = "".join(sorted(first8))
    if sorted_chars != "12345678":
        return False, "Los primeros 8 caracteres deben ser dígitos del 1 al 8 sin repetir.", None

    return True, None, user_id


def compute_next_first8(current_code: str) -> str:
    first8 = current_code[:8]
    direction = current_code[8]
    shift = int(current_code[9])
    if direction == "-":
        return first8[-shift:] + first8[:-shift]
    else:
        return first8[shift:] + first8[:shift]


def compute_next_code(current_code: str) -> str:
    return compute_next_first8(current_code) + current_code[8:]