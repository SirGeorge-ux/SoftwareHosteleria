package crypto

import (
	"testing"
)

func TestEncryptDecrypt(t *testing.T) {
	key := []byte("0123456789abcdef0123456789abcdef") // 32 bytes
	originalText := "Hola Mundo Fantasma - Secret Data"

	cipherText, err := Encrypt(originalText, key)
	if err != nil {
		t.Fatalf("Encryption failed: %v", err)
	}

	if cipherText == originalText {
		t.Fatal("CipherText should not be equal to PlainText")
	}

	decryptedText, err := Decrypt(cipherText, key)
	if err != nil {
		t.Fatalf("Decryption failed: %v", err)
	}

	if decryptedText != originalText {
		t.Fatalf("Expected %s, but got %s", originalText, decryptedText)
	}
}

func TestDecryptInvalidCipher(t *testing.T) {
	key := []byte("0123456789abcdef0123456789abcdef")
	_, err := Decrypt("invalid-hex-string-that-is-too-short", key)
	if err == nil {
		t.Fatal("Expected error for invalid hex string, but got nil")
	}
}
