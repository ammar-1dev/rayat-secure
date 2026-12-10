#!/usr/bin/env python3
"""Generate synthetic R13 PDF safety inputs in a NEW directory.
Test-only dependency: pypdf==6.1.3. No network or institution files are read.
The image-only PDF contains actual raster pixels and no text/font objects.
"""
from pathlib import Path
import argparse
from pypdf import PdfWriter
from pypdf.generic import NameObject, NumberObject, DictionaryObject, DecodedStreamObject
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--output',required=True);a=p.parse_args();out=Path(a.output)
if out.exists()or out.is_symlink():raise SystemExit('Choose a NEW output directory; nothing was overwritten.')
out.mkdir(parents=False)
def text_writer(text):
 w=PdfWriter();page=w.add_blank_page(width=612,height=792);font=DictionaryObject({NameObject('/Type'):NameObject('/Font'),NameObject('/Subtype'):NameObject('/Type1'),NameObject('/BaseFont'):NameObject('/Helvetica')});page[NameObject('/Resources')]=DictionaryObject({NameObject('/Font'):DictionaryObject({NameObject('/F1'):w._add_object(font)})});s=DecodedStreamObject();s.set_data(b'BT /F1 10 Tf 40 740 Td ('+text.encode('ascii')+b') Tj ET');page[NameObject('/Contents')]=w._add_object(s);return w
def write(w,name):
 with (out/name).open('wb')as f:w.write(f)
write(text_writer('Firewall filters network traffic using explicit rules.'),'valid.pdf')
w=text_writer('Synthetic encrypted reference.');w.encrypt('Synthetic-Test-Only-Password');write(w,'encrypted.pdf')
w=PdfWriter()
for _ in range(101):w.add_blank_page(width=612,height=792)
write(w,'101-pages.pdf');write(text_writer('A'*201000),'over-characters.pdf')
w=PdfWriter();page=w.add_blank_page(width=612,height=792);im=DecodedStreamObject();im.set_data(bytes((x+y)%256 for y in range(100)for x in range(100)));im.update({NameObject('/Type'):NameObject('/XObject'),NameObject('/Subtype'):NameObject('/Image'),NameObject('/Width'):NumberObject(100),NameObject('/Height'):NumberObject(100),NameObject('/ColorSpace'):NameObject('/DeviceGray'),NameObject('/BitsPerComponent'):NumberObject(8)});page[NameObject('/Resources')]=DictionaryObject({NameObject('/XObject'):DictionaryObject({NameObject('/Im0'):w._add_object(im)})});s=DecodedStreamObject();s.set_data(b'q 300 0 0 300 100 300 cm /Im0 Do Q');page[NameObject('/Contents')]=w._add_object(s);write(w,'blank-scanned.pdf')
(out/'malformed.pdf').write_bytes(b'%PDF-1.7\n1 0 obj\nnot a valid page object\n%%EOF\n');(out/'disguised.pdf').write_bytes(b'This is not a PDF file.\n');print('Generated 7 synthetic PDF safety inputs in',out)
