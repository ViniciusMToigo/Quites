import { describe, expect, it } from 'vitest';
import {
  crc16,
  formatPixKey,
  isValidPixKey,
  normalizePixKey,
  pixKeyType,
  pixPaymentCode,
} from './pix';

describe('pix', () => {
  it('normalizes each kind of key the way people type it', () => {
    expect(normalizePixKey('cpf', '529.982.247-25')).toBe('52998224725');
    expect(normalizePixKey('cnpj', '11.222.333/0001-81')).toBe('11222333000181');
    expect(normalizePixKey('phone', '(11) 98765-4321')).toBe('+5511987654321');
    expect(normalizePixKey('phone', '+55 11 98765-4321')).toBe('+5511987654321');
    expect(normalizePixKey('email', ' Alice@Example.com ')).toBe('alice@example.com');
    expect(normalizePixKey('random', '123E4567-E89B-12D3-A456-426614174000')).toBe(
      '123e4567-e89b-12d3-a456-426614174000',
    );
  });

  it('rejects keys that are not valid for the chosen kind', () => {
    expect(normalizePixKey('cpf', '529.982.247-26')).toBeNull(); // wrong check digit
    expect(normalizePixKey('cpf', '111.111.111-11')).toBeNull();
    expect(normalizePixKey('phone', '98765-4321')).toBeNull(); // no area code
    expect(normalizePixKey('email', 'alice')).toBeNull();
    expect(normalizePixKey('cnpj', '529.982.247-25')).toBeNull(); // a CPF
  });

  it('matches the API rules on stored keys', () => {
    expect(isValidPixKey('52998224725')).toBe(true);
    expect(isValidPixKey('11987654321')).toBe(false); // a phone without +55 reads as a bad CPF
    expect(isValidPixKey('a'.repeat(71) + '@ex.com')).toBe(false); // over 77 characters
  });

  it('tells the kind of a stored key and formats it for display', () => {
    expect(pixKeyType('+5511987654321')).toBe('phone');
    expect(formatPixKey('+5511987654321')).toBe('+55 (11) 98765-4321');
    expect(formatPixKey('52998224725')).toBe('529.982.247-25');
    expect(formatPixKey('11222333000181')).toBe('11.222.333/0001-81');
    expect(formatPixKey('alice@example.com')).toBe('alice@example.com');
  });

  it('computes the CRC-16/CCITT-FALSE checksum', () => {
    expect(crc16('123456789')).toBe('29B1');
    // The Central Bank's own example code, which ends in 1D3D.
    expect(
      crc16(
        '00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-426655440000' +
          '5204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***6304',
      ),
    ).toBe('1D3D');
  });

  it('builds a payment code with the key, amount and plain-text name', () => {
    const code = pixPaymentCode({ key: '+5511987654321', name: 'João da Silva', amount: 150 });

    expect(code).toBe(
      '000201' +
        '26360014br.gov.bcb.pix0114+5511987654321' +
        '52040000' +
        '5303986' +
        '5406150.00' +
        '5802BR' +
        '5913JOAO DA SILVA' +
        '6006BRASIL' +
        '62070503***' +
        '6304' +
        crc16(code.slice(0, -4)),
    );
  });
});
