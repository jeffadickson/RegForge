//! Check both directions of the generated Rust HAL against the common corpus.
use std::io::{self, BufRead};
use numeric_probe::*;

fn main() {
    let mut count = 0;
    for row in io::stdin().lock().lines() {
        let row = row.unwrap();
        let parts: Vec<_> = row.split_whitespace().collect();
        let v: f64 = parts[1].parse().unwrap();
        let raw: u64 = parts[2].parse().unwrap();
        let physical: f64 = parts[3].parse().unwrap();
        let result = match parts[0] {
            "REVERSE" => (reg_reverse::code_from_v(v), reg_reverse::code_to_v(raw)),
            "WIDE" => (reg_wide::code_from_v(v), reg_wide::code_to_v(raw)),
            "BIPOLAR" => (reg_bipolar::code_from_v(v), reg_bipolar::code_to_v(raw)),
            "SENSOR" => (reg_sensor::code_from_v(v), reg_sensor::code_to_v(raw)),
            "KNOT" => (reg_knot::code_from_v(v), reg_knot::code_to_v(raw)),
            _ => panic!("unknown register"),
        };
        assert_eq!(result, (raw, physical), "{}", row);
        count += 1;
    }
    assert_eq!(count, 30);
    println!("{count} Rust vectors passed");
}
