using System.Security.Cryptography;

using SmartParking.Application.Interfaces;

using SmartParking.Domain.DomainModels;
using SmartParking.Domain.Enums;

namespace SmartParking.Application.Services
{
    public class UserService
    {
        private readonly IUserRepository _userRepository;

        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;


        // ======================================
        // CONSTRUCTOR
        // ======================================

        public UserService(
            IUserRepository userRepository)
        {
            _userRepository =
                userRepository;
        }


        // ======================================
        // CREATE USER
        // ======================================

        public User CreateUser(
            string username,
            string password,
            string fullName,
            UserRole role)
        {
            username =
                username.Trim();

            fullName =
                fullName.Trim();


            if (string.IsNullOrWhiteSpace(
                username))
            {
                throw new Exception(
                    "Username không được để trống"
                );
            }


            if (string.IsNullOrWhiteSpace(
                fullName))
            {
                throw new Exception(
                    "Họ tên không được để trống"
                );
            }


            if (string.IsNullOrWhiteSpace(
                password))
            {
                throw new Exception(
                    "Mật khẩu không được để trống"
                );
            }


            if (password.Length < 6)
            {
                throw new Exception(
                    "Mật khẩu phải có ít nhất 6 ký tự"
                );
            }


            var existingUser =
                _userRepository
                    .GetByUsername(
                        username
                    );


            if (existingUser != null)
            {
                throw new Exception(
                    "Username đã tồn tại"
                );
            }


            var user =
                new User
                {
                    Username =
                        username,

                    PasswordHash =
                        HashPassword(
                            password
                        ),

                    FullName =
                        fullName,

                    Role =
                        role,

                    IsActive =
                        true
                };


            _userRepository.Add(
                user
            );


            return user;
        }


        // ======================================
        // LOGIN
        // ======================================

        public User Login(
            string username,
            string password)
        {
            username =
                username.Trim();


            var user =
                _userRepository
                    .GetByUsername(
                        username
                    );


            if (user == null)
            {
                throw new Exception(
                    "Sai username hoặc mật khẩu"
                );
            }


            if (!user.IsActive)
            {
                throw new Exception(
                    "Tài khoản đã bị khóa"
                );
            }


            bool passwordCorrect =
                VerifyPassword(
                    password,
                    user.PasswordHash
                );


            if (!passwordCorrect)
            {
                throw new Exception(
                    "Sai username hoặc mật khẩu"
                );
            }


            return user;
        }


        // ======================================
        // CHANGE PASSWORD
        // ======================================

        public void ChangePassword(
            int userId,
            string currentPassword,
            string newPassword)
        {
            var user =
                _userRepository
                    .GetById(
                        userId
                    );


            if (user == null)
            {
                throw new Exception(
                    "Không tìm thấy User"
                );
            }


            if (!user.IsActive)
            {
                throw new Exception(
                    "Tài khoản đã bị khóa"
                );
            }


            bool currentPasswordCorrect =
                VerifyPassword(
                    currentPassword,
                    user.PasswordHash
                );


            if (!currentPasswordCorrect)
            {
                throw new Exception(
                    "Mật khẩu hiện tại không đúng"
                );
            }


            if (string.IsNullOrWhiteSpace(
                newPassword))
            {
                throw new Exception(
                    "Mật khẩu mới không được để trống"
                );
            }


            if (newPassword.Length < 6)
            {
                throw new Exception(
                    "Mật khẩu mới phải có ít nhất 6 ký tự"
                );
            }


            user.PasswordHash =
                HashPassword(
                    newPassword
                );


            _userRepository.Update(
                user
            );
        }


        // ======================================
        // DEACTIVATE USER
        // ======================================

        public void DeactivateUser(
            int userId)
        {
            var user =
                _userRepository
                    .GetById(
                        userId
                    );


            if (user == null)
            {
                throw new Exception(
                    "Không tìm thấy User"
                );
            }


            user.IsActive =
                false;


            _userRepository.Update(
                user
            );
        }


        // ======================================
        // ACTIVATE USER
        // ======================================

        public void ActivateUser(
            int userId)
        {
            var user =
                _userRepository
                    .GetById(
                        userId
                    );


            if (user == null)
            {
                throw new Exception(
                    "Không tìm thấy User"
                );
            }


            user.IsActive =
                true;


            _userRepository.Update(
                user
            );
        }


        // ======================================
        // HASH PASSWORD
        // ======================================

        private string HashPassword(
            string password)
        {
            byte[] salt =
                RandomNumberGenerator
                    .GetBytes(
                        SaltSize
                    );


            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    Iterations,
                    HashAlgorithmName.SHA256,
                    HashSize
                );


            string saltText =
                Convert.ToBase64String(
                    salt
                );


            string hashText =
                Convert.ToBase64String(
                    hash
                );


            return
                $"{saltText}:{hashText}";
        }


        // ======================================
        // VERIFY PASSWORD
        // ======================================

        private bool VerifyPassword(
            string password,
            string storedPasswordHash)
        {
            string[] parts =
                storedPasswordHash.Split(
                    ':'
                );


            if (parts.Length != 2)
            {
                return false;
            }


            byte[] salt;

            byte[] storedHash;


            try
            {
                salt =
                    Convert.FromBase64String(
                        parts[0]
                    );


                storedHash =
                    Convert.FromBase64String(
                        parts[1]
                    );
            }
            catch
            {
                return false;
            }


            byte[] computedHash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    Iterations,
                    HashAlgorithmName.SHA256,
                    HashSize
                );


            return CryptographicOperations
                .FixedTimeEquals(
                    storedHash,
                    computedHash
                );
        }
    }
}