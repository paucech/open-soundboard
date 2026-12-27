# Licenze delle librerie usate

`OpenSoundboard.exe` contiene queste librerie, ognuna con la sua licenza.

## NAudio

<https://github.com/naudio/NAudio>

```text
Copyright 2008-2026 Mark Heath

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

## RNNoise

<https://github.com/xiph/rnnoise>

```text
Copyright (c) 2007-2017, 2024 Jean-Marc Valin
Copyright (c) 2023 Amazon
Copyright (c) 2017, Mozilla
Copyright (c) 2005-2017, Xiph.Org Foundation
Copyright (c) 2003-2004, Mark Borgerding

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions
are met:

- Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.

- Redistributions in binary form must reproduce the above copyright
notice, this list of conditions and the following disclaimer in the
documentation and/or other materials provided with the distribution.

- Neither the name of the Xiph.Org Foundation nor the names of its
contributors may be used to endorse or promote products derived from
this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
``AS IS'' AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL THE FOUNDATION
OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## RNNoise.Net

<https://github.com/Yellow-Dog-Man/RNNoise.Net>

```text
MIT License

Copyright (c) 2023 Yellow Dog Man Studios

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## DeepFilterNet

<https://github.com/Rikorose/DeepFilterNet>, con licenza MIT o Apache 2.0, a scelta. È dentro `voicecleaner.dll`, insieme al suo modello DeepFilterNet 3.

```text
The MIT License (MIT)
Copyright (c) 2021 Hendrik Schröter

Permission is hereby granted, free of charge, to any person obtaining a copy of
this software and associated documentation files (the "Software"), to deal in
the Software without restriction, including without limitation the rights to
use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### Le librerie Rust dentro `voicecleaner.dll`

Il codice di ognuna è su `https://crates.io/crates/` seguito dal nome. Dove c'è scelta vale la licenza MIT, con lo stesso testo qui sopra e il copyright indicato. Per prost, che è solo Apache 2.0, il testo è in [LICENSE-APACHE.txt](native/LICENSE-APACHE.txt).

- addr2line 0.21.0, Apache-2.0 OR MIT. Copyright (c) 2016-2018 The gimli Developers
- adler 1.0.2, 0BSD OR MIT OR Apache-2.0. Copyright (C) Jonas Schievink <jonasschievink@gmail.com>
- ahash 0.8.11, MIT OR Apache-2.0. Copyright (c) 2018 Tom Kaitchuck
- aho-corasick 1.1.3, Unlicense OR MIT. Copyright (c) 2015 Andrew Gallant
- anyhow 1.0.82, MIT OR Apache-2.0. David Tolnay
- backtrace 0.3.71, MIT OR Apache-2.0. Copyright (c) 2014 Alex Crichton
- bit-set 0.5.3, MIT/Apache-2.0. Copyright (c) 2016 The Rust Project Developers
- bit-vec 0.6.3, MIT/Apache-2.0. Copyright (c) 2015 The Rust Project Developers
- byteorder 1.5.0, Unlicense OR MIT. Copyright (c) 2015 Andrew Gallant
- bytes 1.6.0, MIT. Copyright (c) 2018 Carl Lerche
- cfg-if 1.0.0, MIT/Apache-2.0. Copyright (c) 2014 Alex Crichton
- const-random 0.1.18, MIT OR Apache-2.0. Copyright (c) 2016 Amanieu d'Antras
- crc32fast 1.4.0, MIT OR Apache-2.0. Copyright (c) 2018 Sam Rijs, Alex Crichton and contributors
- crossbeam-channel 0.5.12, MIT OR Apache-2.0. Copyright (c) 2019 The Crossbeam Project Developers
- crossbeam-utils 0.8.19, MIT OR Apache-2.0. Copyright (c) 2019 The Crossbeam Project Developers
- crunchy 0.2.2, MIT. Vurich
- dlv-list 0.5.2, MIT OR Apache-2.0. Copyright (c) 2022 Scott Godwin
- downcast-rs 1.2.1, MIT/Apache-2.0. Copyright (c) 2020 Ashish Myles and contributors
- dyn-clone 1.0.17, MIT OR Apache-2.0. David Tolnay
- either 1.11.0, MIT OR Apache-2.0. Copyright (c) 2015
- filetime 0.2.23, MIT/Apache-2.0. Copyright (c) 2014 Alex Crichton
- flate2 1.0.30, MIT OR Apache-2.0. Copyright (c) 2014 Alex Crichton
- getrandom 0.2.14, MIT OR Apache-2.0. Copyright (c) 2018-2024 The rust-random Project Developers
- gimli 0.28.1, MIT OR Apache-2.0. Copyright (c) 2015 The Rust Project Developers
- half 2.4.1, MIT OR Apache-2.0. Kathryn Long
- hashbrown 0.14.5, MIT OR Apache-2.0. Copyright (c) 2016 Amanieu d'Antras
- itertools 0.10.5, MIT/Apache-2.0. Copyright (c) 2015
- itertools 0.12.1, MIT OR Apache-2.0. Copyright (c) 2015
- lazy_static 1.4.0, MIT/Apache-2.0. Copyright (c) 2010 The Rust Project Developers
- libc 0.2.154, MIT OR Apache-2.0. Copyright (c) 2014-2020 The Rust Project Developers
- libm 0.2.8, MIT OR Apache-2.0. Copyright (c) 2018 Jorge Aparicio
- log 0.4.21, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- maplit 1.0.2, MIT/Apache-2.0. Copyright (c) 2015
- matrixmultiply 0.3.8, MIT/Apache-2.0. Copyright (c) 2016 - 2023 Ulrik Sverdrup "bluss"
- memchr 2.7.2, Unlicense OR MIT. Copyright (c) 2015 Andrew Gallant
- memmap2 0.9.4, MIT OR Apache-2.0. Copyright (c) 2020 Yevhenii Reizner
- minimal-lexical 0.2.1, MIT/Apache-2.0. Copyright (c) 2009 The Go Authors. All rights reserved.
- miniz_oxide 0.7.2, MIT OR Zlib OR Apache-2.0. Copyright (c) 2017 Frommi
- ndarray 0.15.6, MIT OR Apache-2.0. Copyright (c) 2015 - 2021 Ulrik Sverdrup "bluss",
- nom 7.1.3, MIT. Copyright (c) 2014-2019 Geoffroy Couprie
- num-complex 0.4.5, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- num-integer 0.1.46, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- num-traits 0.2.19, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- object 0.32.2, Apache-2.0 OR MIT. Copyright (c) 2015 The Gimli Developers
- once_cell 1.19.0, MIT OR Apache-2.0. Aleksey Kladov
- ordered-multimap 0.7.3, MIT. Copyright (c) 2018 sgodwincs
- ppv-lite86 0.2.17, MIT/Apache-2.0. Copyright (c) 2019 The CryptoCorrosion Contributors
- primal-check 0.3.3, MIT OR Apache-2.0. Copyright (c) 2014 Huon Wilson
- prost 0.11.9, Apache-2.0. Dan Burkert, Lucio Franco, Tokio Contributors
- quote 1.0.36, MIT OR Apache-2.0. David Tolnay
- rand 0.8.5, MIT OR Apache-2.0. Copyright 2018 Developers of the Rand project
- rand_chacha 0.3.1, MIT OR Apache-2.0. Copyright 2018 Developers of the Rand project
- rand_core 0.6.4, MIT OR Apache-2.0. Copyright 2018 Developers of the Rand project
- rand_distr 0.4.3, MIT OR Apache-2.0. Copyright 2018 Developers of the Rand project
- rawpointer 0.2.1, MIT/Apache-2.0. Copyright (c) 2015
- realfft 3.3.0, MIT. HEnquist
- regex 1.10.4, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- regex-automata 0.4.6, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- regex-syntax 0.8.3, MIT OR Apache-2.0. Copyright (c) 2014 The Rust Project Developers
- rubato 0.14.1, MIT. Copyright (c) 2020 Henrik Enquist
- rust-ini 0.21.0, MIT. Copyright (c) 2014 Y. T. CHUNG
- rustc-demangle 0.1.23, MIT/Apache-2.0. Copyright (c) 2014 Alex Crichton
- rustfft 6.2.0, MIT OR Apache-2.0. Copyright (c) 2015 The RustFFT Developers
- same-file 1.0.6, Unlicense/MIT. Copyright (c) 2017 Andrew Gallant
- scan_fmt 0.2.6, MIT. Copyright (c) 2015 wlentz
- serde 1.0.200, MIT OR Apache-2.0. Erick Tryzelaar, David Tolnay
- smallvec 1.13.2, MIT OR Apache-2.0. Copyright (c) 2018 The Servo Project Developers
- strength_reduce 0.2.4, MIT OR Apache-2.0. Copyright (c) 2015 The RustFFT Developers
- string-interner 0.15.0, MIT/Apache-2.0. Copyright (c) 2020 by Robin Freyler
- syn 1.0.109, MIT OR Apache-2.0. David Tolnay
- syn 2.0.60, MIT OR Apache-2.0. David Tolnay
- tar 0.4.40, MIT/Apache-2.0. Copyright (c) 2014 Alex Crichton
- thiserror 1.0.59, MIT OR Apache-2.0. David Tolnay
- tiny-keccak 2.0.2, CC0-1.0. debris
- tract-core 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-data 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-hir 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-linalg 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-nnef 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-onnx 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-onnx-opl 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-pulse 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- tract-pulse-opl 0.21.4, MIT OR Apache-2.0. Mathieu Poumeyrol
- transpose 0.2.3, MIT OR Apache-2.0. Copyright (c) 2022 The transpose Developers
- trim-in-place 0.1.7, MIT. Copyright (c) 2020 magiclen.org (Ron Li)
- unicode-ident 1.0.12, (MIT OR Apache-2.0) AND Unicode-DFS-2016. David Tolnay; dati Copyright (c) 1991-2022 Unicode, Inc.
- walkdir 2.5.0, Unlicense/MIT. Copyright (c) 2015 Andrew Gallant
- winapi-util 0.1.8, Unlicense OR MIT. Copyright (c) 2017 Andrew Gallant
- windows-sys 0.52.0, MIT OR Apache-2.0. Copyright (c) Microsoft Corporation.
- windows-targets 0.52.5, MIT OR Apache-2.0. Copyright (c) Microsoft Corporation.
- windows_x86_64_gnu 0.52.5, MIT OR Apache-2.0. Copyright (c) Microsoft Corporation.
- zerocopy 0.7.33, BSD-2-Clause OR Apache-2.0 OR MIT. Copyright 2023 The Fuchsia Authors

## .NET, WPF e System.Speech

Di Microsoft e della .NET Foundation, con licenza MIT: <https://github.com/dotnet/runtime/blob/main/LICENSE.TXT> e <https://github.com/dotnet/wpf/blob/main/LICENSE.TXT>.
