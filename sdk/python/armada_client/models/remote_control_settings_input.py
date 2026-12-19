from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RemoteControlSettingsInput")

_WIRE_NAMES = camel_names(
    "Enabled",
    "TunnelUrl",
    "InstanceId",
    "EnrollmentToken",
    "EnrollmentTokenSecret",
    "Password",
    "PasswordSecret",
    "ConnectTimeoutSeconds",
    "HeartbeatIntervalSeconds",
    "ReconnectBaseDelaySeconds",
    "ReconnectMaxDelaySeconds",
    "AllowInvalidCertificates",
)


@_attrs_define
class RemoteControlSettingsInput:
    """
    Attributes:
        enabled (bool | Unset):
        tunnel_url (None | str | Unset):
        instance_id (None | str | Unset):
        enrollment_token (None | str | Unset):
        enrollment_token_secret (None | str | Unset):
        password (None | str | Unset):
        password_secret (None | str | Unset):
        connect_timeout_seconds (int | Unset):
        heartbeat_interval_seconds (int | Unset):
        reconnect_base_delay_seconds (int | Unset):
        reconnect_max_delay_seconds (int | Unset):
        allow_invalid_certificates (bool | Unset):
    """

    enabled: bool | Unset = UNSET
    tunnel_url: None | str | Unset = UNSET
    instance_id: None | str | Unset = UNSET
    enrollment_token: None | str | Unset = UNSET
    enrollment_token_secret: None | str | Unset = UNSET
    password: None | str | Unset = UNSET
    password_secret: None | str | Unset = UNSET
    connect_timeout_seconds: int | Unset = UNSET
    heartbeat_interval_seconds: int | Unset = UNSET
    reconnect_base_delay_seconds: int | Unset = UNSET
    reconnect_max_delay_seconds: int | Unset = UNSET
    allow_invalid_certificates: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        tunnel_url: None | str | Unset
        if isinstance(self.tunnel_url, Unset):
            tunnel_url = UNSET
        else:
            tunnel_url = self.tunnel_url

        instance_id: None | str | Unset
        if isinstance(self.instance_id, Unset):
            instance_id = UNSET
        else:
            instance_id = self.instance_id

        enrollment_token: None | str | Unset
        if isinstance(self.enrollment_token, Unset):
            enrollment_token = UNSET
        else:
            enrollment_token = self.enrollment_token

        enrollment_token_secret: None | str | Unset
        if isinstance(self.enrollment_token_secret, Unset):
            enrollment_token_secret = UNSET
        else:
            enrollment_token_secret = self.enrollment_token_secret

        password: None | str | Unset
        if isinstance(self.password, Unset):
            password = UNSET
        else:
            password = self.password

        password_secret: None | str | Unset
        if isinstance(self.password_secret, Unset):
            password_secret = UNSET
        else:
            password_secret = self.password_secret

        connect_timeout_seconds = self.connect_timeout_seconds

        heartbeat_interval_seconds = self.heartbeat_interval_seconds

        reconnect_base_delay_seconds = self.reconnect_base_delay_seconds

        reconnect_max_delay_seconds = self.reconnect_max_delay_seconds

        allow_invalid_certificates = self.allow_invalid_certificates

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if tunnel_url is not UNSET:
            field_dict["TunnelUrl"] = tunnel_url
        if instance_id is not UNSET:
            field_dict["InstanceId"] = instance_id
        if enrollment_token is not UNSET:
            field_dict["EnrollmentToken"] = enrollment_token
        if enrollment_token_secret is not UNSET:
            field_dict["EnrollmentTokenSecret"] = enrollment_token_secret
        if password is not UNSET:
            field_dict["Password"] = password
        if password_secret is not UNSET:
            field_dict["PasswordSecret"] = password_secret
        if connect_timeout_seconds is not UNSET:
            field_dict["ConnectTimeoutSeconds"] = connect_timeout_seconds
        if heartbeat_interval_seconds is not UNSET:
            field_dict["HeartbeatIntervalSeconds"] = heartbeat_interval_seconds
        if reconnect_base_delay_seconds is not UNSET:
            field_dict["ReconnectBaseDelaySeconds"] = reconnect_base_delay_seconds
        if reconnect_max_delay_seconds is not UNSET:
            field_dict["ReconnectMaxDelaySeconds"] = reconnect_max_delay_seconds
        if allow_invalid_certificates is not UNSET:
            field_dict["AllowInvalidCertificates"] = allow_invalid_certificates

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled", UNSET)

        def _parse_tunnel_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tunnel_url = _parse_tunnel_url(d.pop("TunnelUrl", UNSET))

        def _parse_instance_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instance_id = _parse_instance_id(d.pop("InstanceId", UNSET))

        def _parse_enrollment_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        enrollment_token = _parse_enrollment_token(d.pop("EnrollmentToken", UNSET))

        def _parse_enrollment_token_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        enrollment_token_secret = _parse_enrollment_token_secret(d.pop("EnrollmentTokenSecret", UNSET))

        def _parse_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password = _parse_password(d.pop("Password", UNSET))

        def _parse_password_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password_secret = _parse_password_secret(d.pop("PasswordSecret", UNSET))

        connect_timeout_seconds = d.pop("ConnectTimeoutSeconds", UNSET)

        heartbeat_interval_seconds = d.pop("HeartbeatIntervalSeconds", UNSET)

        reconnect_base_delay_seconds = d.pop("ReconnectBaseDelaySeconds", UNSET)

        reconnect_max_delay_seconds = d.pop("ReconnectMaxDelaySeconds", UNSET)

        allow_invalid_certificates = d.pop("AllowInvalidCertificates", UNSET)

        remote_control_settings_input = cls(
            enabled=enabled,
            tunnel_url=tunnel_url,
            instance_id=instance_id,
            enrollment_token=enrollment_token,
            enrollment_token_secret=enrollment_token_secret,
            password=password,
            password_secret=password_secret,
            connect_timeout_seconds=connect_timeout_seconds,
            heartbeat_interval_seconds=heartbeat_interval_seconds,
            reconnect_base_delay_seconds=reconnect_base_delay_seconds,
            reconnect_max_delay_seconds=reconnect_max_delay_seconds,
            allow_invalid_certificates=allow_invalid_certificates,
        )

        remote_control_settings_input.additional_properties = d
        return remote_control_settings_input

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
