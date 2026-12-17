from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_login_identity_display_enum import RuntimeLoginIdentityDisplayEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_launch_settings_input import RuntimeLoginLaunchSettingsInput


T = TypeVar("T", bound="RuntimeLoginSettingsInput")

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
class RuntimeLoginSettingsInput:
    """
    Attributes:
        managed_root (str | Unset):
        verify_interval_minutes (int | Unset):
        verification_enabled (bool | Unset):
        renewal_enabled (bool | Unset):
        probe_timeout_seconds (int | Unset):
        expiry_warning_days (int | Unset):
        identity_display (RuntimeLoginIdentityDisplayEnum | Unset):
        admiral_opens_sign_in_terminal (bool | Unset):
        renewal_lead_minutes (int | Unset):
        usage_refresh_minutes (int | Unset):
        launch (RuntimeLoginLaunchSettingsInput | Unset):
        antigravity_minimum_version (str | Unset):
        antigravity_known_good_versions (list[str] | Unset):
        antigravity_probe_timeout_seconds (int | Unset):
    """

    managed_root: str | Unset = UNSET
    verify_interval_minutes: int | Unset = UNSET
    verification_enabled: bool | Unset = UNSET
    renewal_enabled: bool | Unset = UNSET
    probe_timeout_seconds: int | Unset = UNSET
    expiry_warning_days: int | Unset = UNSET
    identity_display: RuntimeLoginIdentityDisplayEnum | Unset = UNSET
    admiral_opens_sign_in_terminal: bool | Unset = UNSET
    renewal_lead_minutes: int | Unset = UNSET
    usage_refresh_minutes: int | Unset = UNSET
    launch: RuntimeLoginLaunchSettingsInput | Unset = UNSET
    antigravity_minimum_version: str | Unset = UNSET
    antigravity_known_good_versions: list[str] | Unset = UNSET
    antigravity_probe_timeout_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        managed_root = self.managed_root

        verify_interval_minutes = self.verify_interval_minutes

        verification_enabled = self.verification_enabled

        renewal_enabled = self.renewal_enabled

        probe_timeout_seconds = self.probe_timeout_seconds

        expiry_warning_days = self.expiry_warning_days

        identity_display: str | Unset = UNSET
        if not isinstance(self.identity_display, Unset):
            identity_display = self.identity_display.value

        admiral_opens_sign_in_terminal = self.admiral_opens_sign_in_terminal

        renewal_lead_minutes = self.renewal_lead_minutes

        usage_refresh_minutes = self.usage_refresh_minutes

        launch: dict[str, Any] | Unset = UNSET
        if not isinstance(self.launch, Unset):
            launch = self.launch.to_dict()

        antigravity_minimum_version = self.antigravity_minimum_version

        antigravity_known_good_versions: list[str] | Unset = UNSET
        if not isinstance(self.antigravity_known_good_versions, Unset):
            antigravity_known_good_versions = self.antigravity_known_good_versions

        antigravity_probe_timeout_seconds = self.antigravity_probe_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if managed_root is not UNSET:
            field_dict["ManagedRoot"] = managed_root
        if verify_interval_minutes is not UNSET:
            field_dict["VerifyIntervalMinutes"] = verify_interval_minutes
        if verification_enabled is not UNSET:
            field_dict["VerificationEnabled"] = verification_enabled
        if renewal_enabled is not UNSET:
            field_dict["RenewalEnabled"] = renewal_enabled
        if probe_timeout_seconds is not UNSET:
            field_dict["ProbeTimeoutSeconds"] = probe_timeout_seconds
        if expiry_warning_days is not UNSET:
            field_dict["ExpiryWarningDays"] = expiry_warning_days
        if identity_display is not UNSET:
            field_dict["IdentityDisplay"] = identity_display
        if admiral_opens_sign_in_terminal is not UNSET:
            field_dict["AdmiralOpensSignInTerminal"] = admiral_opens_sign_in_terminal
        if renewal_lead_minutes is not UNSET:
            field_dict["RenewalLeadMinutes"] = renewal_lead_minutes
        if usage_refresh_minutes is not UNSET:
            field_dict["UsageRefreshMinutes"] = usage_refresh_minutes
        if launch is not UNSET:
            field_dict["Launch"] = launch
        if antigravity_minimum_version is not UNSET:
            field_dict["AntigravityMinimumVersion"] = antigravity_minimum_version
        if antigravity_known_good_versions is not UNSET:
            field_dict["AntigravityKnownGoodVersions"] = antigravity_known_good_versions
        if antigravity_probe_timeout_seconds is not UNSET:
            field_dict["AntigravityProbeTimeoutSeconds"] = antigravity_probe_timeout_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_launch_settings_input import RuntimeLoginLaunchSettingsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        managed_root = d.pop("ManagedRoot", UNSET)

        verify_interval_minutes = d.pop("VerifyIntervalMinutes", UNSET)

        verification_enabled = d.pop("VerificationEnabled", UNSET)

        renewal_enabled = d.pop("RenewalEnabled", UNSET)

        probe_timeout_seconds = d.pop("ProbeTimeoutSeconds", UNSET)

        expiry_warning_days = d.pop("ExpiryWarningDays", UNSET)

        _identity_display = d.pop("IdentityDisplay", UNSET)
        identity_display: RuntimeLoginIdentityDisplayEnum | Unset
        if isinstance(_identity_display, Unset):
            identity_display = UNSET
        else:
            identity_display = RuntimeLoginIdentityDisplayEnum(_identity_display)

        admiral_opens_sign_in_terminal = d.pop("AdmiralOpensSignInTerminal", UNSET)

        renewal_lead_minutes = d.pop("RenewalLeadMinutes", UNSET)

        usage_refresh_minutes = d.pop("UsageRefreshMinutes", UNSET)

        _launch = d.pop("Launch", UNSET)
        launch: RuntimeLoginLaunchSettingsInput | Unset
        if isinstance(_launch, Unset):
            launch = UNSET
        else:
            launch = RuntimeLoginLaunchSettingsInput.from_dict(_launch)

        antigravity_minimum_version = d.pop("AntigravityMinimumVersion", UNSET)

        antigravity_known_good_versions = cast(list[str], d.pop("AntigravityKnownGoodVersions", UNSET))

        antigravity_probe_timeout_seconds = d.pop("AntigravityProbeTimeoutSeconds", UNSET)

        runtime_login_settings_input = cls(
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

        runtime_login_settings_input.additional_properties = d
        return runtime_login_settings_input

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
