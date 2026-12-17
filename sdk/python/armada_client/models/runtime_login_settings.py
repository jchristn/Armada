from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_login_identity_display_enum import RuntimeLoginIdentityDisplayEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_launch_settings import RuntimeLoginLaunchSettings


T = TypeVar("T", bound="RuntimeLoginSettings")

_WIRE_NAMES = camel_names(
    "ManagedRoot",
    "VerifyIntervalMinutes",
    "VerificationEnabled",
    "RenewalEnabled",
    "ProbeTimeoutSeconds",
    "ExpiryWarningDays",
    "IdentityDisplay",
    "AdmiralOpensSignInTerminal",
    "RenewalLeadMinutes",
    "UsageRefreshMinutes",
    "Launch",
    "AntigravityMinimumVersion",
    "AntigravityKnownGoodVersions",
    "AntigravityProbeTimeoutSeconds",
)


@_attrs_define
class RuntimeLoginSettings:
    """
    Attributes:
        managed_root (str):
        verify_interval_minutes (int):
        verification_enabled (bool):
        renewal_enabled (bool):
        probe_timeout_seconds (int):
        expiry_warning_days (int):
        identity_display (RuntimeLoginIdentityDisplayEnum):
        admiral_opens_sign_in_terminal (bool):
        renewal_lead_minutes (int):
        usage_refresh_minutes (int):
        launch (RuntimeLoginLaunchSettings):
        antigravity_minimum_version (str):
        antigravity_known_good_versions (list[str]):
        antigravity_probe_timeout_seconds (int):
    """

    managed_root: str
    verify_interval_minutes: int
    verification_enabled: bool
    renewal_enabled: bool
    probe_timeout_seconds: int
    expiry_warning_days: int
    identity_display: RuntimeLoginIdentityDisplayEnum
    admiral_opens_sign_in_terminal: bool
    renewal_lead_minutes: int
    usage_refresh_minutes: int
    launch: RuntimeLoginLaunchSettings
    antigravity_minimum_version: str
    antigravity_known_good_versions: list[str]
    antigravity_probe_timeout_seconds: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        managed_root = self.managed_root

        verify_interval_minutes = self.verify_interval_minutes

        verification_enabled = self.verification_enabled

        renewal_enabled = self.renewal_enabled

        probe_timeout_seconds = self.probe_timeout_seconds

        expiry_warning_days = self.expiry_warning_days

        identity_display = self.identity_display.value

        admiral_opens_sign_in_terminal = self.admiral_opens_sign_in_terminal

        renewal_lead_minutes = self.renewal_lead_minutes

        usage_refresh_minutes = self.usage_refresh_minutes

        launch = self.launch.to_dict()

        antigravity_minimum_version = self.antigravity_minimum_version

        antigravity_known_good_versions = self.antigravity_known_good_versions

        antigravity_probe_timeout_seconds = self.antigravity_probe_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ManagedRoot": managed_root,
                "VerifyIntervalMinutes": verify_interval_minutes,
                "VerificationEnabled": verification_enabled,
                "RenewalEnabled": renewal_enabled,
                "ProbeTimeoutSeconds": probe_timeout_seconds,
                "ExpiryWarningDays": expiry_warning_days,
                "IdentityDisplay": identity_display,
                "AdmiralOpensSignInTerminal": admiral_opens_sign_in_terminal,
                "RenewalLeadMinutes": renewal_lead_minutes,
                "UsageRefreshMinutes": usage_refresh_minutes,
                "Launch": launch,
                "AntigravityMinimumVersion": antigravity_minimum_version,
                "AntigravityKnownGoodVersions": antigravity_known_good_versions,
                "AntigravityProbeTimeoutSeconds": antigravity_probe_timeout_seconds,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_launch_settings import RuntimeLoginLaunchSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        managed_root = d.pop("ManagedRoot")

        verify_interval_minutes = d.pop("VerifyIntervalMinutes")

        verification_enabled = d.pop("VerificationEnabled")

        renewal_enabled = d.pop("RenewalEnabled")

        probe_timeout_seconds = d.pop("ProbeTimeoutSeconds")

        expiry_warning_days = d.pop("ExpiryWarningDays")

        identity_display = RuntimeLoginIdentityDisplayEnum(d.pop("IdentityDisplay"))

        admiral_opens_sign_in_terminal = d.pop("AdmiralOpensSignInTerminal")

        renewal_lead_minutes = d.pop("RenewalLeadMinutes")

        usage_refresh_minutes = d.pop("UsageRefreshMinutes")

        launch = RuntimeLoginLaunchSettings.from_dict(d.pop("Launch"))

        antigravity_minimum_version = d.pop("AntigravityMinimumVersion")

        antigravity_known_good_versions = cast(list[str], d.pop("AntigravityKnownGoodVersions"))

        antigravity_probe_timeout_seconds = d.pop("AntigravityProbeTimeoutSeconds")

        runtime_login_settings = cls(
            managed_root=managed_root,
            verify_interval_minutes=verify_interval_minutes,
            verification_enabled=verification_enabled,
            renewal_enabled=renewal_enabled,
            probe_timeout_seconds=probe_timeout_seconds,
            expiry_warning_days=expiry_warning_days,
            identity_display=identity_display,
            admiral_opens_sign_in_terminal=admiral_opens_sign_in_terminal,
            renewal_lead_minutes=renewal_lead_minutes,
            usage_refresh_minutes=usage_refresh_minutes,
            launch=launch,
            antigravity_minimum_version=antigravity_minimum_version,
            antigravity_known_good_versions=antigravity_known_good_versions,
            antigravity_probe_timeout_seconds=antigravity_probe_timeout_seconds,
        )

        runtime_login_settings.additional_properties = d
        return runtime_login_settings

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
