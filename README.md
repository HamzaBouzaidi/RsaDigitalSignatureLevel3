# RSA Digital Signature - Level 3

This repository contains a three-application Windows Forms implementation of an RSA digital signature workflow.

## Projects

- `RsaSignerApp` - Application 1. The sender enters a message, signs it with an RSA private key, and sends the message, signature, and public key to Application 2.
- `RsaProxyApp` - Application 2. The proxy receives the packet, lets the user manually modify the signature, and forwards the packet to Application 3.
- `RsaVerifierApp` - Application 3. The receiver verifies the signature using the public key and displays whether the packet is valid or tampered with.
- `RsaSignatureShared` - Shared RSA, JSON, and TCP socket code.

## Socket Ports

- Application 1 sends to Application 2 on `127.0.0.1:5001`.
- Application 2 sends to Application 3 on `127.0.0.1:5002`.

## How To Run The Demo

1. Open `RsaDigitalSignatureLevel3.sln` in Visual Studio.
2. Start `RsaVerifierApp`.
3. Start `RsaProxyApp`.
4. Start `RsaSignerApp`.
5. In Application 1, enter a message and click `Sign and send to Application 2`.
6. In Application 2, either forward the signature unchanged or edit it manually. The `Tamper signature` button changes one character for a quick invalid test.
7. Click `Forward to Application 3`.
8. Application 3 shows `VALID` if the original signature was forwarded, or `INVALID` if the signature was modified.

## Build From Terminal

```powershell
dotnet build RsaDigitalSignatureLevel3.sln -m:1
```

## Explanation For Demonstration

The sender creates an RSA key pair. The private key stays inside Application 1, while the public key is sent with the message.

When signing, Application 1 hashes the message with SHA-256 and signs that hash using the RSA private key. The generated signature is Base64 encoded so it can be transferred in JSON.

Application 3 receives the message, signature, and public key. It hashes the received message with SHA-256 again, then uses the RSA public key to verify that the signature matches that hash.

If Application 2 changes even one character of the signature, verification fails because the signature no longer corresponds to the message hash and public key. This proves that digital signatures detect tampering and confirm that the message was signed by the holder of the private key.
