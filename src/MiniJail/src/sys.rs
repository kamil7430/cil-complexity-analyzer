use std::ffi::OsString;
use std::io;
use std::mem::size_of;
use std::os::unix::ffi::OsStringExt;
use std::ptr::null_mut;

use libc::{c_long, c_void, pid_t};

#[cfg(target_arch = "x86_64")]
pub const AUDIT_ARCH: u32 = 0xC000_003E;
#[cfg(target_arch = "aarch64")]
pub const AUDIT_ARCH: u32 = 0xC000_00B7;

const PTRACE_GET_SYSCALL_INFO: i32 = 0x420e;

pub enum SyscallStop {
    Entry { arch: u32, nr: u64, args: [u64; 6] },
    Exit { ret: i64 },
    Other,
}

#[repr(C)]
#[derive(Default)]
struct RawSyscallInfo {
    op: u8,
    _pad: [u8; 3],
    arch: u32,
    instruction_pointer: u64,
    stack_pointer: u64,
    data: [u64; 8],
}

fn check(ret: c_long) -> io::Result<()> {
    if ret < 0 { Err(io::Error::last_os_error()) } else { Ok(()) }
}

pub fn set_options(tid: pid_t, options: i32) -> io::Result<()> {
    check(unsafe { libc::ptrace(libc::PTRACE_SETOPTIONS, tid, null_mut::<c_void>(), options as c_long) })
}

pub fn resume(tid: pid_t, signal: i32) -> io::Result<()> {
    check(unsafe { libc::ptrace(libc::PTRACE_SYSCALL, tid, null_mut::<c_void>(), signal as c_long) })
}

pub fn syscall_stop(tid: pid_t) -> io::Result<SyscallStop> {
    let mut info = RawSyscallInfo::default();
    check(unsafe {
        libc::ptrace(PTRACE_GET_SYSCALL_INFO, tid, size_of::<RawSyscallInfo>(), &raw mut info)
    })?;
    Ok(match info.op {
        1 => SyscallStop::Entry {
            arch: info.arch,
            nr: info.data[0],
            args: info.data[1..7].try_into().unwrap(),
        },
        2 => SyscallStop::Exit { ret: info.data[0] as i64 },
        _ => SyscallStop::Other,
    })
}

#[cfg(target_arch = "x86_64")]
pub fn skip_syscall(tid: pid_t) -> io::Result<()> {
    const ORIG_RAX: usize = 15 * 8;
    check(unsafe { libc::ptrace(libc::PTRACE_POKEUSER, tid, ORIG_RAX, -1 as c_long) })
}

#[cfg(target_arch = "x86_64")]
pub fn set_return(tid: pid_t, value: i64) -> io::Result<()> {
    const RAX: usize = 10 * 8;
    check(unsafe { libc::ptrace(libc::PTRACE_POKEUSER, tid, RAX, value as c_long) })
}

#[cfg(target_arch = "aarch64")]
fn regset(request: i32, tid: pid_t, kind: usize, data: *mut c_void, len: usize) -> io::Result<()> {
    let mut iov = libc::iovec { iov_base: data, iov_len: len };
    check(unsafe { libc::ptrace(request, tid, kind, &raw mut iov) })
}

#[cfg(target_arch = "aarch64")]
pub fn skip_syscall(tid: pid_t) -> io::Result<()> {
    const NT_ARM_SYSTEM_CALL: usize = 0x404;
    let mut nr: i32 = -1;
    regset(libc::PTRACE_SETREGSET, tid, NT_ARM_SYSTEM_CALL, (&raw mut nr).cast(), 4)
}

#[cfg(target_arch = "aarch64")]
pub fn set_return(tid: pid_t, value: i64) -> io::Result<()> {
    const NT_PRSTATUS: usize = 1;
    let mut regs = [0u64; 34]; // x0..x30, sp, pc, pstate
    let len = size_of_val(&regs);
    regset(libc::PTRACE_GETREGSET, tid, NT_PRSTATUS, (&raw mut regs).cast(), len)?;
    regs[0] = value as u64;
    regset(libc::PTRACE_SETREGSET, tid, NT_PRSTATUS, (&raw mut regs).cast(), len)
}

pub fn read_cstring(tid: pid_t, addr: u64) -> io::Result<OsString> {
    let mut bytes = Vec::new();
    let mut word_addr = addr & !7;
    let mut skip = (addr & 7) as usize;
    while bytes.len() < libc::PATH_MAX as usize {
        let word = unsafe {
            *libc::__errno_location() = 0;
            let word = libc::ptrace(libc::PTRACE_PEEKDATA, tid, word_addr, null_mut::<c_void>());
            if word == -1 && *libc::__errno_location() != 0 {
                return Err(io::Error::last_os_error());
            }
            word
        };
        for byte in word.to_ne_bytes().into_iter().skip(skip) {
            if byte == 0 {
                return Ok(OsString::from_vec(bytes));
            }
            bytes.push(byte);
        }
        skip = 0;
        word_addr = word_addr.wrapping_add(8);
    }
    Err(io::Error::from_raw_os_error(libc::ENAMETOOLONG))
}
