using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kinetix.App.Helpers;

namespace Kinetix.App.Features.Auth;

public partial class AuthView : UserControl
{
    public AuthView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            MotionBehavior.RunEntrance(AuthCard, durationMs: 320, offsetY: 10.0);
            if (DataContext is AuthViewModel vm)
            {
                SlideAuthTab(vm.IsRegisterMode, animate: false);
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(AuthViewModel.IsRegisterMode))
                    {
                        SlideAuthTab(vm.IsRegisterMode, animate: true);
                    }
                    else if (e.PropertyName == nameof(AuthViewModel.IsPasswordVisible) && !vm.IsPasswordVisible)
                    {
                        if (PasswordInput.Password != vm.Password)
                            PasswordInput.Password = vm.Password;
                        if (ConfirmPasswordInput.Password != vm.ConfirmPassword)
                            ConfirmPasswordInput.Password = vm.ConfirmPassword;
                    }
                    else if (e.PropertyName == nameof(AuthViewModel.Password) && string.IsNullOrEmpty(vm.Password) && PasswordInput.Password.Length > 0)
                    {
                        PasswordInput.Password = string.Empty;
                    }
                    else if (e.PropertyName == nameof(AuthViewModel.ConfirmPassword) && string.IsNullOrEmpty(vm.ConfirmPassword) && ConfirmPasswordInput.Password.Length > 0)
                    {
                        ConfirmPasswordInput.Password = string.Empty;
                    }
                };
            }
        };
    }

    private void SlideAuthTab(bool isRegister, bool animate)
    {
        double halfWidth = AuthTabGrid.ActualWidth / 2.0;
        if (halfWidth <= 0) halfWidth = 178.0;
        double targetX = isRegister ? halfWidth : 0.0;

        if (!animate || MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation)
        {
            AuthTabSliderTransform.BeginAnimation(TranslateTransform.XProperty, null);
            AuthTabSliderTransform.X = targetX;
            return;
        }

        var anim = new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        AuthTabSliderTransform.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is AuthViewModel vm && sender is PasswordBox pb)
            vm.Password = pb.Password;
    }

    private void OnConfirmPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is AuthViewModel vm && sender is PasswordBox pb)
            vm.ConfirmPassword = pb.Password;
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is AuthViewModel vm && vm.SubmitCommand.CanExecute(null))
        {
            vm.SubmitCommand.Execute(null);
            e.Handled = true;
        }
    }
}
