from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.remote_tunnel_state_enum import RemoteTunnelStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.remote_tunnel_capability_manifest import RemoteTunnelCapabilityManifest


T = TypeVar("T", bound="RemoteTunnelStatus")

_WIRE_NAMES = camel_names(
    "Enabled",
    "State",
    "ReconnectAttempts",
    "CapabilityManifest",
    "TunnelUrl",
    "InstanceId",
    "LastConnectAttemptUtc",
    "ConnectedUtc",
    "LastHeartbeatUtc",
    "LastDisconnectUtc",
    "LastError",
    "LastErrorCode",
    "LatencyMs",
)


@_attrs_define
class RemoteTunnelStatus:
    """
    Attributes:
        enabled (bool):
        state (RemoteTunnelStateEnum):
        reconnect_attempts (int):
        capability_manifest (RemoteTunnelCapabilityManifest):
        tunnel_url (None | str | Unset):
        instance_id (None | str | Unset):
        last_connect_attempt_utc (datetime.datetime | None | Unset):
        connected_utc (datetime.datetime | None | Unset):
        last_heartbeat_utc (datetime.datetime | None | Unset):
        last_disconnect_utc (datetime.datetime | None | Unset):
        last_error (None | str | Unset):
        last_error_code (None | str | Unset):
        latency_ms (int | None | Unset):
    """

    enabled: bool
    state: RemoteTunnelStateEnum
    reconnect_attempts: int
    capability_manifest: RemoteTunnelCapabilityManifest
    tunnel_url: None | str | Unset = UNSET
    instance_id: None | str | Unset = UNSET
    last_connect_attempt_utc: datetime.datetime | None | Unset = UNSET
    connected_utc: datetime.datetime | None | Unset = UNSET
    last_heartbeat_utc: datetime.datetime | None | Unset = UNSET
    last_disconnect_utc: datetime.datetime | None | Unset = UNSET
    last_error: None | str | Unset = UNSET
    last_error_code: None | str | Unset = UNSET
    latency_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        state = self.state.value

        reconnect_attempts = self.reconnect_attempts

        capability_manifest = self.capability_manifest.to_dict()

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

        last_connect_attempt_utc: None | str | Unset
        if isinstance(self.last_connect_attempt_utc, Unset):
            last_connect_attempt_utc = UNSET
        elif isinstance(self.last_connect_attempt_utc, datetime.datetime):
            last_connect_attempt_utc = utc_text(self.last_connect_attempt_utc)
        else:
            last_connect_attempt_utc = self.last_connect_attempt_utc

        connected_utc: None | str | Unset
        if isinstance(self.connected_utc, Unset):
            connected_utc = UNSET
        elif isinstance(self.connected_utc, datetime.datetime):
            connected_utc = utc_text(self.connected_utc)
        else:
            connected_utc = self.connected_utc

        last_heartbeat_utc: None | str | Unset
        if isinstance(self.last_heartbeat_utc, Unset):
            last_heartbeat_utc = UNSET
        elif isinstance(self.last_heartbeat_utc, datetime.datetime):
            last_heartbeat_utc = utc_text(self.last_heartbeat_utc)
        else:
            last_heartbeat_utc = self.last_heartbeat_utc

        last_disconnect_utc: None | str | Unset
        if isinstance(self.last_disconnect_utc, Unset):
            last_disconnect_utc = UNSET
        elif isinstance(self.last_disconnect_utc, datetime.datetime):
            last_disconnect_utc = utc_text(self.last_disconnect_utc)
        else:
            last_disconnect_utc = self.last_disconnect_utc

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        last_error_code: None | str | Unset
        if isinstance(self.last_error_code, Unset):
            last_error_code = UNSET
        else:
            last_error_code = self.last_error_code

        latency_ms: int | None | Unset
        if isinstance(self.latency_ms, Unset):
            latency_ms = UNSET
        else:
            latency_ms = self.latency_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Enabled": enabled,
                "State": state,
                "ReconnectAttempts": reconnect_attempts,
                "CapabilityManifest": capability_manifest,
            }
        )
        if tunnel_url is not UNSET:
            field_dict["TunnelUrl"] = tunnel_url
        if instance_id is not UNSET:
            field_dict["InstanceId"] = instance_id
        if last_connect_attempt_utc is not UNSET:
            field_dict["LastConnectAttemptUtc"] = last_connect_attempt_utc
        if connected_utc is not UNSET:
            field_dict["ConnectedUtc"] = connected_utc
        if last_heartbeat_utc is not UNSET:
            field_dict["LastHeartbeatUtc"] = last_heartbeat_utc
        if last_disconnect_utc is not UNSET:
            field_dict["LastDisconnectUtc"] = last_disconnect_utc
        if last_error is not UNSET:
            field_dict["LastError"] = last_error
        if last_error_code is not UNSET:
            field_dict["LastErrorCode"] = last_error_code
        if latency_ms is not UNSET:
            field_dict["LatencyMs"] = latency_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.remote_tunnel_capability_manifest import RemoteTunnelCapabilityManifest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled")

        state = RemoteTunnelStateEnum(d.pop("State"))

        reconnect_attempts = d.pop("ReconnectAttempts")

        capability_manifest = RemoteTunnelCapabilityManifest.from_dict(d.pop("CapabilityManifest"))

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

        def _parse_last_connect_attempt_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_connect_attempt_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_connect_attempt_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_connect_attempt_utc = _parse_last_connect_attempt_utc(d.pop("LastConnectAttemptUtc", UNSET))

        def _parse_connected_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                connected_utc_type_0 = datetime.datetime.fromisoformat(data)

                return connected_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        connected_utc = _parse_connected_utc(d.pop("ConnectedUtc", UNSET))

        def _parse_last_heartbeat_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_heartbeat_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_heartbeat_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_heartbeat_utc = _parse_last_heartbeat_utc(d.pop("LastHeartbeatUtc", UNSET))

        def _parse_last_disconnect_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_disconnect_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_disconnect_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_disconnect_utc = _parse_last_disconnect_utc(d.pop("LastDisconnectUtc", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        def _parse_last_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error_code = _parse_last_error_code(d.pop("LastErrorCode", UNSET))

        def _parse_latency_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        latency_ms = _parse_latency_ms(d.pop("LatencyMs", UNSET))

        remote_tunnel_status = cls(
            enabled=enabled,
            state=state,
            reconnect_attempts=reconnect_attempts,
            capability_manifest=capability_manifest,
            tunnel_url=tunnel_url,
            instance_id=instance_id,
            last_connect_attempt_utc=last_connect_attempt_utc,
            connected_utc=connected_utc,
            last_heartbeat_utc=last_heartbeat_utc,
            last_disconnect_utc=last_disconnect_utc,
            last_error=last_error,
            last_error_code=last_error_code,
            latency_ms=latency_ms,
        )

        remote_tunnel_status.additional_properties = d
        return remote_tunnel_status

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
