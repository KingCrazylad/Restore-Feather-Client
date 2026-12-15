#![cfg_attr(not(test), windows_subsystem = "windows")]
use std::os::windows::fs::OpenOptionsExt;
use std::{
    env,
    ffi::c_void,
    fs::File,
    io::{self, Read},
    path::{Component, Path},
    process::ExitCode,
    ptr::null_mut,
    thread,
};
type Handle = *mut c_void;
#[link(name = "bcrypt")]
extern "system" {
    fn BCryptOpenAlgorithmProvider(
        p: *mut Handle,
        id: *const u16,
        provider: *const u16,
        flags: u32,
    ) -> i32;
    fn BCryptCloseAlgorithmProvider(p: Handle, flags: u32) -> i32;
    fn BCryptCreateHash(
        p: Handle,
        h: *mut Handle,
        obj: *mut u8,
        n: u32,
        key: *const u8,
        k: u32,
        flags: u32,
    ) -> i32;
    fn BCryptHashData(h: Handle, b: *const u8, n: u32, flags: u32) -> i32;
    fn BCryptFinishHash(h: Handle, b: *mut u8, n: u32, flags: u32) -> i32;
    fn BCryptDestroyHash(h: Handle) -> i32;
}
struct Algorithm(Handle);
struct Hash(Handle);
impl Drop for Algorithm {
    fn drop(&mut self) {
        unsafe {
            BCryptCloseAlgorithmProvider(self.0, 0);
        }
    }
}
impl Drop for Hash {
    fn drop(&mut self) {
        unsafe {
            BCryptDestroyHash(self.0);
        }
    }
}
fn check(code: i32) -> io::Result<()> {
    if code != 0 {
        Err(io::Error::other("Windows digest failed"))
    } else {
        Ok(())
    }
}
impl Algorithm {
    fn open() -> io::Result<Self> {
        let name: Vec<u16> = "SHA256\0".encode_utf16().collect();
        let mut alg = null_mut();
        unsafe {
            check(BCryptOpenAlgorithmProvider(
                &mut alg,
                name.as_ptr(),
                std::ptr::null(),
                0,
            ))?;
        }
        Ok(Self(alg))
    }
    fn digest(&self, mut file: impl Read, buf: &mut [u8]) -> io::Result<String> {
        let mut handle = null_mut();
        unsafe {
            check(BCryptCreateHash(
                self.0,
                &mut handle,
                null_mut(),
                0,
                std::ptr::null(),
                0,
                0,
            ))?;
        }
        let hash = Hash(handle);
        loop {
            let n = file.read(buf)?;
            if n == 0 {
                break;
            }
            unsafe {
                check(BCryptHashData(hash.0, buf.as_ptr(), n as u32, 0))?;
            }
        }
        let mut out = [0u8; 32];
        unsafe {
            check(BCryptFinishHash(hash.0, out.as_mut_ptr(), 32, 0))?;
        }
        Ok(out.iter().map(|v| format!("{v:02X}")).collect())
    }
}
fn verify(root: &Path, manifest: &str) -> io::Result<Vec<File>> {
    let mut entries = Vec::new();
    for line in manifest.trim_start_matches('\u{feff}').lines() {
        let (digest, name) = line.split_once(' ').ok_or(io::ErrorKind::InvalidData)?;
        if digest.len() != 64
            || name.is_empty()
            || Path::new(name)
                .components()
                .any(|c| !matches!(c, Component::Normal(_)))
        {
            return Err(io::ErrorKind::InvalidData.into());
        }
        let path = root.join(name);
        let size = path.metadata()?.len();
        entries.push((size, digest, path));
    }
    if entries.is_empty() {
        return Err(io::ErrorKind::InvalidData.into());
    }
    entries.sort_unstable_by_key(|e| std::cmp::Reverse(e.0));
    let workers = thread::available_parallelism()
        .map_or(2, usize::from)
        .min(4);
    thread::scope(|scope| {
        let mut jobs = Vec::new();
        for index in 0..workers {
            let list = &entries;
            jobs.push(scope.spawn(move || -> io::Result<Vec<File>> {
                let alg = Algorithm::open()?;
                let mut buffer = vec![0; 256 * 1024];
                let mut files = Vec::new();
                for (_, expected, path) in list.iter().skip(index).step_by(workers) {
                    let mut f = File::options().read(true).share_mode(1).open(path)?;
                    if alg.digest(&mut f, &mut buffer)? != *expected {
                        return Err(io::ErrorKind::InvalidData.into());
                    }
                    files.push(f);
                }
                Ok(files)
            }));
        }
        let mut all = Vec::new();
        for job in jobs {
            all.extend(job.join().map_err(|_| io::ErrorKind::Other)??)
        }
        Ok(all)
    })
}
fn run() -> io::Result<()> {
    verify(
        &env::current_dir()?,
        include_str!("../runtime/prepared.txt"),
    )?;
    Ok(())
}
fn main() -> ExitCode {
    if run().is_ok() {
        ExitCode::SUCCESS
    } else {
        ExitCode::FAILURE
    }
}
#[test]
fn sha256() {
    assert_eq!(
        Algorithm::open()
            .unwrap()
            .digest(&b"abc"[..], &mut [0; 2])
            .unwrap(),
        "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD"
    );
}
#[test]
fn reject_escape() {
    assert!(verify(Path::new("."), &format!("{} ../file", "0".repeat(64))).is_err());
}
