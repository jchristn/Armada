from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.health_ports import HealthPorts
    from ..models.remote_tunnel_status import RemoteTunnelStatus
    from ..models.runtime_login_health import RuntimeLoginHealth


T = TypeVar("T", bound="ServerHealth")

_WIRE_NAMES = camel_names(
    "Status",
    "Timestamp",
    "StartUtc",
    "Uptime",
    "Version",
    "ContractVersion",
    "BuildVersion",
    "Ports",
    "RemoteTunnel",
    "HostedMode",
    "CommitHash",
    "RuntimeLogins",
    "PortalUrl",
)


@_attrs_define
class ServerHealth:
    """
    Attributes:
        status (str):
        timestamp (datetime.datetime):
        start_utc (datetime.datetime):
        uptime (str):
        version (str):
        contract_version (str):
        build_version (str):
        ports (HealthPorts):
        remote_tunnel (RemoteTunnelStatus):
        hosted_mode (bool):
        commit_hash (None | str | Unset):
        runtime_logins (None | RuntimeLoginHealth | Unset):
        portal_url (None | str | Unset):
    """

    status: str
    timestamp: datetime.datetime
    start_utc: datetime.datetime
    uptime: str
    version: str
    contract_version: str
    build_version: str
    ports: HealthPorts
    remote_tunnel: RemoteTunnelStatus
    hosted_mode: bool
    commit_hash: None | str | Unset = UNSET
    runtime_logins: None | RuntimeLoginHealth | Unset = UNSET
    portal_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runtime_login_health import RuntimeLoginHealth  # noqa: PLC0415

        status = self.status

        timestamp = utc_text(self.timestamp)

        start_utc = utc_text(self.start_utc)

        uptime = self.uptime

        version = self.version

        contract_version = self.contract_version

        build_version = self.build_version

        ports = self.ports.to_dict()

        remote_tunnel = self.remote_tunnel.to_dict()

        hosted_mode = self.hosted_mode

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        runtime_logins: dict[str, Any] | None | Unset
        if isinstance(self.runtime_logins, Unset):
            runtime_logins = UNSET
        elif isinstance(self.runtime_logins, RuntimeLoginHealth):
            runtime_logins = self.runtime_logins.to_dict()
        else:
            runtime_logins = self.runtime_logins

        portal_url: None | str | Unset
        if isinstance(self.portal_url, Unset):
            portal_url = UNSET
        else:
            portal_url = self.portal_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Timestamp": timestamp,
                "StartUtc": start_utc,
                "Uptime": uptime,
                "Version": version,
                "ContractVersion": contract_version,
                "BuildVersion": build_version,
                "Ports": ports,
                "RemoteTunnel": remote_tunnel,
                "HostedMode": hosted_mode,
            }
        )
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if runtime_logins is not UNSET:
            field_dict["RuntimeLogins"] = runtime_logins
        if portal_url is not UNSET:
            field_dict["PortalUrl"] = portal_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.health_ports import HealthPorts  # noqa: PLC0415
        from ..models.remote_tunnel_status import RemoteTunnelStatus  # noqa: PLC0415
        from ..models.runtime_login_health import RuntimeLoginHealth  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        timestamp = datetime.datetime.fromisoformat(d.pop("Timestamp"))

        start_utc = datetime.datetime.fromisoformat(d.pop("StartUtc"))

        uptime = d.pop("Uptime")

        version = d.pop("Version")

        contract_version = d.pop("ContractVersion")

        build_version = d.pop("BuildVersion")

        ports = HealthPorts.from_dict(d.pop("Ports"))

        remote_tunnel = RemoteTunnelStatus.from_dict(d.pop("RemoteTunnel"))

        hosted_mode = d.pop("HostedMode")

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_runtime_logins(data: object) -> None | RuntimeLoginHealth | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                runtime_logins_type_0 = RuntimeLoginHealth.from_dict(data)

                return runtime_logins_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginHealth | Unset, data)

        runtime_logins = _parse_runtime_logins(d.pop("RuntimeLogins", UNSET))

        def _parse_portal_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        portal_url = _parse_portal_url(d.pop("PortalUrl", UNSET))

        server_health = cls(
            status=status,
            timestamp=timestamp,
            start_utc=start_utc,
            uptime=uptime,
            version=version,
            contract_version=contract_version,
            build_version=build_version,
            ports=ports,
            remote_tunnel=remote_tunnel,
            hosted_mode=hosted_mode,
            commit_hash=commit_hash,
            runtime_logins=runtime_logins,
            portal_url=portal_url,
        )

        server_health.additional_properties = d
        return server_health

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
