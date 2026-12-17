from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mux_endpoint_info import MuxEndpointInfo


T = TypeVar("T", bound="MuxEndpointShowResult")

_WIRE_NAMES = camel_names(
    "ContractVersion",
    "Success",
    "ConfigDirectory",
    "ErrorCode",
    "ErrorMessage",
    "HarborId",
    "Endpoint",
)


@_attrs_define
class MuxEndpointShowResult:
    """
    Attributes:
        contract_version (int):
        success (bool):
        config_directory (str):
        error_code (str):
        error_message (str):
        harbor_id (None | str | Unset):
        endpoint (MuxEndpointInfo | None | Unset):
    """

    contract_version: int
    success: bool
    config_directory: str
    error_code: str
    error_message: str
    harbor_id: None | str | Unset = UNSET
    endpoint: MuxEndpointInfo | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.mux_endpoint_info import MuxEndpointInfo  # noqa: PLC0415

        contract_version = self.contract_version

        success = self.success

        config_directory = self.config_directory

        error_code = self.error_code

        error_message = self.error_message

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        endpoint: dict[str, Any] | None | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        elif isinstance(self.endpoint, MuxEndpointInfo):
            endpoint = self.endpoint.to_dict()
        else:
            endpoint = self.endpoint

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ContractVersion": contract_version,
                "Success": success,
                "ConfigDirectory": config_directory,
                "ErrorCode": error_code,
                "ErrorMessage": error_message,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mux_endpoint_info import MuxEndpointInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        contract_version = d.pop("ContractVersion")

        success = d.pop("Success")

        config_directory = d.pop("ConfigDirectory")

        error_code = d.pop("ErrorCode")

        error_message = d.pop("ErrorMessage")

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_endpoint(data: object) -> MuxEndpointInfo | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                endpoint_type_0 = MuxEndpointInfo.from_dict(data)

                return endpoint_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MuxEndpointInfo | None | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        mux_endpoint_show_result = cls(
            contract_version=contract_version,
            success=success,
            config_directory=config_directory,
            error_code=error_code,
            error_message=error_message,
            harbor_id=harbor_id,
            endpoint=endpoint,
        )

        mux_endpoint_show_result.additional_properties = d
        return mux_endpoint_show_result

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
