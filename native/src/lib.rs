//! Portable filename pairing. The host owns paths, display, and user confirmations.
//! No directory recursion and no changes to the source files here.
use std::{collections::HashMap, slice, str};

#[derive(Default)]
struct Group {
    jpeg: Vec<usize>,
    raw: Vec<usize>,
    unsafe_entry: bool,
}

/// Each record is a one-byte kind followed by a case-normalized stem.
/// Lowercase kinds denote links, which invalidate the entire pairing.
/// -1 = no counterpart, -2 = ambiguous, -3 = ambiguous (first item).
fn pair(input: &str, result: &mut [i32]) -> bool {
    let mut groups: HashMap<&str, Group> = HashMap::new();
    let mut count = 0;
    for (i, rec) in input.split_terminator('\0').enumerate() {
        if i >= result.len() || rec.len() < 2 || !rec.is_char_boundary(1) {
            return false;
        }
        let kind = rec.as_bytes()[0];
        let g = groups.entry(&rec[1..]).or_default();
        match kind {
            b'J' | b'j' => g.jpeg.push(i),
            b'R' | b'r' => g.raw.push(i),
            _ => return false,
        }
        g.unsafe_entry |= kind.is_ascii_lowercase();
        count += 1;
    }
    if count != result.len() { return false; }
    result.fill(-1);
    for g in groups.values() {
        if g.unsafe_entry || g.jpeg.len() > 1 || g.raw.len() > 1 {
            for (n, i) in g.jpeg.iter().chain(&g.raw).enumerate() {
                result[*i] = if n == 0 { -3 } else { -2 };
            }
        } else if let (Some(j), Some(r)) = (g.jpeg.first(), g.raw.first()) {
            result[*j] = *r as i32;
            result[*r] = *j as i32;
        }
    }
    true
}

/// # Safety
/// data points to len bytes and output to count writable i32s, disjoint for this call.
#[no_mangle]
pub unsafe extern "C" fn photo_pairs(data: *const u8, len: i32, output: *mut i32, count: i32) -> i32 {
    if data.is_null() || output.is_null() || len <= 0 || count <= 0 { return 0; }
    let Ok(input) = str::from_utf8(slice::from_raw_parts(data, len as usize)) else {return 0;};
    pair(input, slice::from_raw_parts_mut(output, count as usize)) as i32
}

#[test]
fn paired_and_ambiguous() {
    let mut out = [0; 8];
    assert!(pair("J猫\0R猫\0J1\0R1\0R1\0J2\0r3\0R4\0", &mut out));
    assert_eq!(out,[1,0,-3,-2,-2,-1,-3,-1]);
    assert!(!pair("R1\0",&mut out));
}
#[test]
fn large_folder() {
    let mut data = String::new();
    for i in 0..50000 {data.push_str(&format!("J{i}\0R{i}\0"));}
    let mut out = vec![0; 100000];
    assert!(pair(&data,&mut out));
    for (i, value) in out.iter().enumerate() {assert_eq!(*value, (i ^ 1) as i32);}
}
