from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mux_endpoint_info import MuxEndpointInfo


T = TypeVar("T", bound="MuxEndpointPage")

_WIRE_NAMES = camel_names(
    "ContractVersion",
    "ConfigDirectory",
    "ErrorCode",
    "ErrorMessage",
    "Success",
    "TotalRecords",
    "Objects",
    "TotalMs",
    "HarborId",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class MuxEndpointPage:
    """
    Attributes:
        contract_version (int):
        config_directory (str):
        error_code (str):
        error_message (str):
        success (bool):
        total_records (int):
        objects (list[MuxEndpointInfo]):
        total_ms (float):
        harbor_id (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    contract_version: int
    config_directory: str
    error_code: str
    error_message: str
    success: bool
    total_records: int
    objects: list[MuxEndpointInfo]
    total_ms: float
    harbor_id: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        contract_version = self.contract_version

        config_directory = self.config_directory

        error_code = self.error_code

        error_message = self.error_message

        success = self.success

        total_records = self.total_records

        objects = []
        for objects_item_data in self.objects:
            objects_item = objects_item_data.to_dict()
            objects.append(objects_item)

        total_ms = self.total_ms

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ContractVersion": contract_version,
                "ConfigDirectory": config_directory,
                "ErrorCode": error_code,
                "ErrorMessage": error_message,
                "Success": success,
                "TotalRecords": total_records,
                "Objects": objects,
                "TotalMs": total_ms,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mux_endpoint_info import MuxEndpointInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        contract_version = d.pop("ContractVersion")

        config_directory = d.pop("ConfigDirectory")

        error_code = d.pop("ErrorCode")

        error_message = d.pop("ErrorMessage")

        success = d.pop("Success")

        total_records = d.pop("TotalRecords")

        objects = []
        _objects = d.pop("Objects")
        for objects_item_data in _objects:
            objects_item = MuxEndpointInfo.from_dict(objects_item_data)

            objects.append(objects_item)

        total_ms = d.pop("TotalMs")

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        mux_endpoint_page = cls(
            contract_version=contract_version,
            config_directory=config_directory,
            error_code=error_code,
            error_message=error_message,
            success=success,
            total_records=total_records,
            objects=objects,
            total_ms=total_ms,
            harbor_id=harbor_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        mux_endpoint_page.additional_properties = d
        return mux_endpoint_page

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
