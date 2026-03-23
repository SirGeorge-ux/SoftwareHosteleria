package main

import (
	"crypto/sha256"
	"encoding/hex"
	"encoding/json"
	"fmt"
	"log"
	"net/http"
	"os"

	"encryption-service/crypto"
)

type EncryptRequest struct {
	PlainText string `json:"plainText"`
}

type DecryptRequest struct {
	CipherText string `json:"cipherText"`
}

type HashRequest struct {
	Data string `json:"data"`
}

type Response struct {
	Result string `json:"result,omitempty"`
	Error  string `json:"error,omitempty"`
}

var encryptionKey []byte

func init() {
	// Rule V Placeholder Key (Must be 32 bytes for AES-256)
	keyStr := os.Getenv("ENCRYPTION_KEY")
	if keyStr == "" {
		keyStr = "0123456789abcdef0123456789abcdef" // 32 chars = 32 bytes
	}
	encryptionKey = []byte(keyStr)
}

func encryptHandler(w http.ResponseWriter, r *http.Request) {
	var req EncryptRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, err.Error(), http.StatusBadRequest)
		return
	}

	result, err := crypto.Encrypt(req.PlainText, encryptionKey)
	if err != nil {
		json.NewEncoder(w).Encode(Response{Error: err.Error()})
		return
	}

	json.NewEncoder(w).Encode(Response{Result: result})
}

func decryptHandler(w http.ResponseWriter, r *http.Request) {
	var req DecryptRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, err.Error(), http.StatusBadRequest)
		return
	}

	result, err := crypto.Decrypt(req.CipherText, encryptionKey)
	if err != nil {
		json.NewEncoder(w).Encode(Response{Error: err.Error()})
		return
	}

	json.NewEncoder(w).Encode(Response{Result: result})
}

func hashHandler(w http.ResponseWriter, r *http.Request) {
	var req HashRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, err.Error(), http.StatusBadRequest)
		return
	}

	hash := sha256.Sum256([]byte(req.Data))
	result := hex.EncodeToString(hash[:])

	json.NewEncoder(w).Encode(Response{Result: result})
}

func main() {
	http.HandleFunc("/encrypt", encryptHandler)
	http.HandleFunc("/decrypt", decryptHandler)
	http.HandleFunc("/hash", hashHandler)

	fmt.Println("Encryption Service (Go) running on port 5200...")
	log.Fatal(http.ListenAndServe(":5200", nil))
}
