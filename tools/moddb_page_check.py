#!/usr/bin/env python3
"""Checks the Mod DB description (docs/moddb-description.html) before it is pasted into the page.

    python3 tools/moddb_page_check.py [docs/moddb-description.html]

The Mod DB keeps a description in a TEXT column and refuses one over 65,535 bytes ("Excessive size", vsmoddb
edit-mod.php), measured after its editor has rewritten it: TinyMCE writes × – … ‹ › as named entities and puts
block tags on their own lines. This estimates that size, and checks what a reader would trip over:

  - tags closed in the order they were opened, and no tag the site strips (script, style, form...);
  - ids unique and without spaces (the site drops others);
  - every in-page link pointing at a heading or at a folded bar itself, never at something inside a bar
    (a bar's text is hidden until it is opened, so a link into it lands nowhere);
  - no bar inside a bar;
  - every heading in the contents list.

A bar is the site's spoiler: <div class="spoiler" id="..."><div class="spoiler-toggle">title</div>
<div class="spoiler-text">...</div></div>.
"""
import os
import re
import sys
from html.parser import HTMLParser

LIMIT = 65535
ENTITIES = {'×': '&times;', '–': '&ndash;', '…': '&hellip;', '°': '&deg;', '‹': '&lsaquo;', '›': '&rsaquo;',
            '↔': '&harr;', '—': '&mdash;', 'é': '&eacute;'}
VOID = {'br', 'img', 'hr'}
STRIPPED = {'script', 'style', 'link', 'meta', 'object', 'applet', 'canvas', 'video', 'audio', 'embed', 'form'}


def stored(page):
    """The page roughly as the site's editor hands it over."""
    t = page
    for ch, ent in ENTITIES.items():
        t = t.replace(ch, ent)
    t = re.sub(r'(<div class="spoiler"[^>]*>)(<div class="spoiler-toggle">)', r'\1\n\2', t)
    t = re.sub(r'(</div>)(<div class="spoiler-text">)', r'\1\n\2', t)
    return t.replace('</div></div>', '</div>\n</div>')


class Page(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=False)
        self.stack, self.ids, self.inpage, self.outside, self.problems = [], {}, [], [], []
        self.bars = self.shown = self.folded = 0

    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        cls = a.get('class', '')
        if tag not in VOID:
            self.stack.append((tag, cls))
        inside = sum(1 for _, c in self.stack[:-1] if c == 'spoiler-text')
        if cls == 'spoiler':
            self.bars += 1
            if inside:
                self.problems.append('a bar inside a bar: %s' % a.get('id'))
        if 'id' in a:
            if a['id'] in self.ids:
                self.problems.append('id used twice: ' + a['id'])
            if ' ' in a['id']:
                self.problems.append('id with a space: ' + a['id'])
            self.ids[a['id']] = (tag, cls, inside)
        if tag == 'a':
            href = a.get('href', '')
            (self.inpage if href.startswith('#') else self.outside).append(href)
        if tag in STRIPPED:
            self.problems.append('the site strips <%s>' % tag)
        for k in a:
            if k.startswith('on'):
                self.problems.append('the site strips the attribute ' + k)

    def handle_endtag(self, tag):
        if not self.stack or self.stack[-1][0] != tag:
            self.problems.append('</%s> closes while <%s> is open (line %d)'
                                 % (tag, self.stack[-1][0] if self.stack else 'nothing', self.getpos()[0]))
            for i in range(len(self.stack) - 1, -1, -1):
                if self.stack[i][0] == tag:
                    del self.stack[i:]
                    break
            return
        self.stack.pop()

    def handle_data(self, data):
        if '<' in data or '>' in data:
            self.problems.append('a bare < or > in text: ' + data.strip()[:60])
        n = len(data.strip())
        if any(c == 'spoiler-text' for _, c in self.stack):
            self.folded += n
        else:
            self.shown += n


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '..', 'docs', 'moddb-description.html')
    page = open(path, encoding='utf-8').read()
    p = Page()
    p.feed(page)
    p.close()
    problems = p.problems
    if p.stack:
        problems.append('left open at the end: ' + ' > '.join(t for t, _ in p.stack))
    for href in p.inpage:
        target = p.ids.get(href[1:])
        if not target:
            problems.append('link to nothing: ' + href)
        elif target[2]:
            problems.append('link into a folded bar: ' + href)
        elif not (target[0] == 'h2' or target[1] == 'spoiler'):
            problems.append('link to something that is neither a heading nor a bar: ' + href)
    contents = re.search(r'<p><strong>Contents</strong></p>\s*(<ul>.*?\n</ul>)\s*<h2', page, re.S)
    listed = re.findall(r'href="#([^"]+)"', contents.group(1)) if contents else []
    if not contents:
        problems.append('no contents list found')
    for i, (tag, _, _) in p.ids.items():
        if tag == 'h2' and i not in listed:
            problems.append('heading not in the contents list: ' + i)
    size = len(stored(page).encode('utf-8'))
    if size > LIMIT:
        problems.append('too long for the Mod DB: about %d bytes as stored, the limit is %d' % (size, LIMIT))
    print('%d bytes as written; about %d as the Mod DB stores it (limit %d, %d left)'
          % (len(page.encode('utf-8')), size, LIMIT, LIMIT - size))
    print('%d bars, %d in-page links (%d in the contents list), %d links to other sites'
          % (p.bars, len(p.inpage), len(listed), len(p.outside)))
    print('text shown while every bar is folded: %d characters; folded away: %d' % (p.shown, p.folded))
    for href in sorted(set(p.outside)):
        print('  ' + href)
    for x in problems:
        print('PROBLEM: ' + x)
    print('no problems' if not problems else '%d problem(s)' % len(problems))
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
