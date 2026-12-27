#!/usr/bin/env python3
"""Formulas for the screen and the page: a small part of TeX turned into MathML, which every browser can draw.

    python3 Tools/laws/tex.py '\\frac{a}{b}'        prints the MathML

Known: letters, digits, + - = < > ( ) [ ] | , . / ! ' : ;  ^{} _{}  \\frac{}{} \\sqrt{} \\sqrt[n]{} \\left( \\right) \\text{} \\mathrm{}
\\mathbf{} \\mathcal{} \\dot{} \\ddot{} \\bar{} \\hat{} \\vec{} \\tilde{} \\overline{} \\underbrace is not known.  \\sum \\int \\oint \\prod
Greek letters, the signs in SIGNS below, and spaces \\, \\; \\quad. Whatever else is written raises an error, so that a
formula that cannot be drawn is found at once.
"""
import re
import sys

GREEK = dict(zip("alpha beta gamma delta epsilon varepsilon zeta eta theta vartheta iota kappa lambda mu nu xi pi rho sigma tau upsilon phi varphi chi psi omega "
                 "Gamma Delta Theta Lambda Xi Pi Sigma Phi Psi Omega".split(),
                 "α β γ δ ϵ ε ζ η θ ϑ ι κ λ μ ν ξ π ρ σ τ υ ϕ φ χ ψ ω Γ Δ Θ Λ Ξ Π Σ Φ Ψ Ω".split()))
SIGNS = {"cdot": "·", "times": "×", "approx": "≈", "propto": "∝", "le": "≤", "leq": "≤", "ge": "≥", "geq": "≥", "ne": "≠", "neq": "≠", "to": "→",
         "rightarrow": "→", "leftarrow": "←", "rightleftharpoons": "⇌", "leftrightarrow": "↔", "Rightarrow": "⇒", "pm": "±", "mp": "∓",
         "partial": "∂", "nabla": "∇", "infty": "∞", "sim": "∼", "simeq": "≃", "equiv": "≡", "in": "∈", "subset": "⊂", "cup": "∪", "cap": "∩",
         "langle": "⟨", "rangle": "⟩", "ll": "≪", "gg": "≫", "ldots": "…", "dots": "…", "cdots": "⋯", "circ": "∘", "degree": "°", "odot": "⊙",
         "oplus": "⊕", "otimes": "⊗", "ast": "∗", "star": "⋆", "prime": "′", "mid": "|", "parallel": "∥", "perp": "⊥", "forall": "∀",
         "exists": "∃", "neg": "¬", "Box": "□", "dagger": "†", "vert": "|", "Vert": "‖", "lfloor": "⌊", "rfloor": "⌋", "lceil": "⌈", "rceil": "⌉"}
LETTERS = {"hbar": "ℏ", "ell": "ℓ", "Re": "ℜ", "Im": "ℑ", "aleph": "ℵ"}
WORDS = "ln log exp sin cos tan sinh cosh tanh arcsin arccos arctan min max det dim lim sup inf cov var Pr tr".split()
BIG = {"sum": "∑", "prod": "∏", "int": "∫", "oint": "∮"}
MARKS = {"dot": "˙", "ddot": "¨", "bar": "¯", "overline": "¯", "hat": "^", "vec": "→", "tilde": "~"}
SPACES = {",": "0.17em", ":": "0.22em", ";": "0.28em", "!": "-0.17em", " ": "0.25em", "quad": "1em", "qquad": "2em"}
CAL = dict(zip("ABCDEFGHIJKLMNOPQRSTUVWXYZ", "𝒜ℬ𝒞𝒟ℰℱ𝒢ℋℐ𝒥𝒦ℒℳ𝒩𝒪𝒫𝒬ℛ𝒮𝒯𝒰𝒱𝒲𝒳𝒴𝒵"))
WORD_GAP = '<mspace width="0.14em"/>'
TOKEN = re.compile(r"\\[A-Za-z]+|\\.|[A-Za-z]|[0-9]+(?:\.[0-9]+)?|\s+|.", re.S)


class Unknown(ValueError):
    pass


def esc(t):
    return t.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


class _Reader:
    def __init__(self, text):
        self.t = [x for x in TOKEN.findall(text) if not x.isspace()]
        self.raw = text
        self.i = 0

    def peek(self):
        return self.t[self.i] if self.i < len(self.t) else None

    def next(self):
        x = self.peek()
        if x is None:
            raise Unknown("the formula ends too soon: " + self.raw)
        self.i += 1
        return x

    def words(self):
        """The plain text of \\text{...}, spaces and all: read from the raw formula."""
        if self.next() != "{":
            raise Unknown("\\text needs {}: " + self.raw)
        out = []
        depth = 1
        while True:
            x = self.next()
            if x == "{":
                depth += 1
            elif x == "}":
                depth -= 1
                if depth == 0:
                    return out
            out.append(x)

    def group(self):
        if self.peek() == "{":
            self.next()
            row = self.row("}")
            self.next()
            return row
        x = self.peek()
        if x is not None and len(x) > 1 and x.isdigit():                 # as TeX reads it: \tfrac12 is one half, x^23 is x² and then 3
            self.t[self.i:self.i + 1] = [x[0], x[1:]]
        return self.atom()

    def row(self, end=None):
        parts = []
        while self.peek() is not None and self.peek() != end and not (end == "\\right" and self.peek() == "\\right"):
            word = (self.peek() or "")[1:] in WORDS
            part = self.scripted()
            if word and parts and not parts[-1].startswith(("<mo>", "<mo ", "<mspace")):     # "k ln W", not "kln W"
                parts.append('<mspace width="0.17em"/>')
            parts.append(part)
        if end is not None and self.peek() is None:
            raise Unknown(f"a {end} is missing: " + self.raw)
        return parts[0] if len(parts) == 1 else "<mrow>" + "".join(parts) + "</mrow>"

    def scripted(self):
        big = self.peek() in ("\\sum", "\\prod")
        base = self.atom()
        sub = sup = None
        primes = 0
        gap = WORD_GAP if base.endswith(WORD_GAP + "</mrow>") and self.peek() in ("^", "_", "'") else ""
        if gap:                                              # log₁₀ x: the room of the word comes after its index
            base = base.replace(gap, "")
        while self.peek() in ("^", "_", "'"):
            k = self.next()
            if k == "'":
                primes += 1
            elif k == "^":
                sup = self.group()
            else:
                sub = self.group()
        if primes and sup is None and sub is None:           # the sign ′ stands high by itself: not raised once more
            return f'<mrow>{base}<mo lspace="0" rspace="0" form="postfix">{"′" * primes}</mo></mrow>'
        if primes:
            p = "<mo>" + "′" * primes + "</mo>"
            sup = p if sup is None else f"<mrow>{p}{sup}</mrow>"
        if sub is None and sup is None:
            return base
        a, b, ab = ("munder", "mover", "munderover") if big else ("msub", "msup", "msubsup")
        if sup is None:
            out = f"<{a}>{base}{sub}</{a}>"
        elif sub is None:
            out = f"<{b}>{base}{sup}</{b}>"
        else:
            out = f"<{ab}>{base}{sub}{sup}</{ab}>"
        return f"<mrow>{out}{gap}</mrow>" if gap else out

    def fence(self):
        x = self.next()
        if x == ".":
            return ""
        if x.startswith("\\"):
            x = {"\\{": "{", "\\}": "}", "\\|": "‖"}.get(x) or SIGNS.get(x[1:])
            if x is None:
                raise Unknown("unknown bracket: " + self.raw)
        return f'<mo stretchy="true" fence="true">{esc(x)}</mo>'

    def atom(self):
        x = self.next()
        if x == "{":
            row = self.row("}")
            self.next()
            return row
        if not x.startswith("\\"):
            if x.isdigit() or re.fullmatch(r"[0-9.]+", x):
                return f"<mn>{x}</mn>"
            if x.isalpha():
                return f"<mi>{x}</mi>"
            if x in "+-=<>()[]|,./!:;*%":
                y = {"-": "−", "*": "∗"}.get(x, x)
                stretch = ' stretchy="false"' if x in "()[]|" else ""
                return f"<mo{stretch}>{esc(y)}</mo>"
            if x in "^_&}":
                raise Unknown(f"{x} at the wrong place: " + self.raw)
            return f"<mi>{esc(x)}</mi>"
        n = x[1:]
        if n in GREEK:
            up = ' mathvariant="normal"' if n[0].isupper() else ""
            return f"<mi{up}>{GREEK[n]}</mi>"
        if n in LETTERS:
            return f"<mi>{LETTERS[n]}</mi>"
        if n in WORDS:
            return f"<mrow><mi>{n}</mi>{WORD_GAP}</mrow>"
        if n in BIG:
            return f'<mo largeop="true">{BIG[n]}</mo>'
        if n in SIGNS:
            return f"<mo>{SIGNS[n]}</mo>"
        if n in SPACES:
            return f'<mspace width="{SPACES[n]}"/>'
        if n in ("{", "}", "%", "$", "#", "&", "|"):
            return f"<mo>{esc({'|': '‖'}.get(n, n))}</mo>"
        if n in ("frac", "dfrac", "tfrac"):
            a = self.group()
            return f"<mfrac>{a}{self.group()}</mfrac>"
        if n == "sqrt":
            if self.peek() == "[":
                self.next()
                root = []
                while self.peek() != "]":
                    root.append(self.scripted())
                self.next()
                return f"<mroot>{self.group()}<mrow>{''.join(root)}</mrow></mroot>"
            return f"<msqrt>{self.group()}</msqrt>"
        if n == "left":
            a = self.fence()
            row = self.row("\\right")
            self.next()
            return f"<mrow>{a}{row}{self.fence()}</mrow>"
        if n in ("text", "mathrm", "operatorname", "mathbf"):
            start = self.i
            words = self.words()
            # the spaces were dropped by the reader: find them again in the raw text
            plain = "".join(words)
            for m in re.finditer(r"\\(?:text|mathrm|operatorname|mathbf)\s*\{([^{}]*)\}", self.raw):
                if re.sub(r"\s+", "", m.group(1)) == plain:
                    plain = m.group(1)
                    break
            plain = "".join(GREEK.get(t[1:], SIGNS.get(t[1:], t)) if t.startswith("\\") else t for t in re.findall(r"\\[A-Za-z]+|.", plain, re.S))
            if n == "mathbf":
                return f'<mi mathvariant="bold">{esc(plain)}</mi>'
            if n == "text":
                return f"<mtext>{esc(plain).replace(' ', '&#160;')}</mtext>"
            return f'<mi mathvariant="normal">{esc(plain)}</mi>'
        if n == "mathcal":
            return "<mi>" + "".join(CAL.get(t, t) for t in self.words()) + "</mi>"
        if n in MARKS:
            return f'<mover accent="true">{self.group()}<mo stretchy="{"true" if n == "overline" else "false"}">{MARKS[n]}</mo></mover>'
        raise Unknown(f"\\{n} is not known here: " + self.raw)


def mathml(text, display=True):
    r = _Reader(text)
    row = r.row()
    if r.peek() is not None:
        raise Unknown("something is left over: " + text)
    return f'<math xmlns="http://www.w3.org/1998/Math/MathML" display="{"block" if display else "inline"}"><mrow>{row}</mrow></math>'


if __name__ == "__main__":
    print(mathml(sys.argv[1]))
