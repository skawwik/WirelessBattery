//! `batteryhub-engine`: читает все устройства и печатает список одной строкой JSON на каждую
//! строку ввода. Закрывается вместе с WirelessBattery (конец ввода). Дополнение к BatteryHub,
//! та же лицензия GPL-3.0-or-later. От `batteryhub-json` отличается тем, что не выходит после
//! чтения: паузы между запросами к устройствам драйверы помнят только в работающем процессе.
#![cfg(windows)]

use std::io::{BufRead, Write};
use std::sync::mpsc;

use batteryhub::DeviceStatus;

/// Строка JSON только из ASCII: кодировка консоли не важна.
fn text(s: &str) -> String {
    let mut o = String::from("\"");
    for u in s.encode_utf16() {
        match u {
            0x22 => o.push_str("\\\""),
            0x5C => o.push_str("\\\\"),
            0x20..=0x7E => o.push(u as u8 as char),
            _ => o.push_str(&format!("\\u{u:04x}")),
        }
    }
    o.push('"');
    o
}

fn line(list: &[DeviceStatus]) -> String {
    let items: Vec<String> = list
        .iter()
        .map(|s| {
            let detail = if s.detail.is_empty() { s.buds.and_then(|b| b.levels()).unwrap_or_default() } else { s.detail.clone() };
            let hw = s.hw.map(|(v, p)| format!("{v:04X}:{p:04X}")).unwrap_or_default();
            format!(
                "{{\"key\":{},\"name\":{},\"via\":{},\"hw\":{},\"percent\":{},\"level\":{},\"detail\":{},\"charging\":{},\"asleep\":{},\"connected\":{}}}",
                text(&s.key), text(&s.name), text(&s.via), text(&hw), s.percent, text(&s.level_text), text(&detail), s.charging || s.full, s.asleep, s.connected
            )
        })
        .collect();
    format!("[{}]\n", items.join(","))
}

fn main() {
    batteryhub::i18n::set_language("ru");
    let (ask, asked) = mpsc::channel();
    std::thread::spawn(move || {
        for l in std::io::stdin().lock().lines() {
            if l.is_err() || ask.send(()).is_err() {
                break;
            }
        }
        std::process::exit(0); // программа закрылась, даже если чтение ещё идёт
    });
    while asked.recv().is_ok() {
        let json = line(&batteryhub::poll_all_devices());
        let mut out = std::io::stdout().lock();
        if out.write_all(json.as_bytes()).and_then(|_| out.flush()).is_err() {
            break;
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn ascii_json() {
        let s = DeviceStatus { key: "a\"b\\".into(), name: "Мышь\n".into(), percent: 77, hw: Some((0x46D, 0xC547)), full: true, ..Default::default() };
        let j = line(&[s]);
        assert!(j.is_ascii() && j.starts_with("[{\"key\":\"a\\\"b\\\\\",\"name\":\"\\u041c\\u044b\\u0448\\u044c\\u000a\",") && j.ends_with("}]\n"), "{j}");
        assert!(j.contains("\"hw\":\"046D:C547\",\"percent\":77,") && j.contains("\"charging\":true"));
        assert_eq!(line(&[]), "[]\n");
    }
}
