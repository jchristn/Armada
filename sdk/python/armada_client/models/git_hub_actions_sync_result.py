from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GitHubActionsSyncResult")

_WIRE_NAMES = camel_names(
    "ProviderName",
    "CreatedCount",
    "UpdatedCount",
    "PageNumber",
    "PageSize",
    "SourceTotalCount",
    "SourceTotalPages",
    "FetchedCount",
    "FilteredOutCount",
    "CheckRunIds",
    "VesselId",
    "DeploymentId",
)


@_attrs_define
class GitHubActionsSyncResult:
    """
    Attributes:
        provider_name (str):
        created_count (int):
        updated_count (int):
        page_number (int):
        page_size (int):
        source_total_count (int):
        source_total_pages (int):
        fetched_count (int):
        filtered_out_count (int):
        check_run_ids (list[str]):
        vessel_id (None | str | Unset):
        deployment_id (None | str | Unset):
    """

    provider_name: str
    created_count: int
    updated_count: int
    page_number: int
    page_size: int
    source_total_count: int
    source_total_pages: int
    fetched_count: int
    filtered_out_count: int
    check_run_ids: list[str]
    vessel_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider_name = self.provider_name

        created_count = self.created_count

        updated_count = self.updated_count

        page_number = self.page_number

        page_size = self.page_size

        source_total_count = self.source_total_count

        source_total_pages = self.source_total_pages

        fetched_count = self.fetched_count

        filtered_out_count = self.filtered_out_count

        check_run_ids = self.check_run_ids

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ProviderName": provider_name,
                "CreatedCount": created_count,
                "UpdatedCount": updated_count,
                "PageNumber": page_number,
                "PageSize": page_size,
                "SourceTotalCount": source_total_count,
                "SourceTotalPages": source_total_pages,
                "FetchedCount": fetched_count,
                "FilteredOutCount": filtered_out_count,
                "CheckRunIds": check_run_ids,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        provider_name = d.pop("ProviderName")

        created_count = d.pop("CreatedCount")

        updated_count = d.pop("UpdatedCount")

        page_number = d.pop("PageNumber")

        page_size = d.pop("PageSize")

        source_total_count = d.pop("SourceTotalCount")

        source_total_pages = d.pop("SourceTotalPages")

        fetched_count = d.pop("FetchedCount")

        filtered_out_count = d.pop("FilteredOutCount")

        check_run_ids = cast(list[str], d.pop("CheckRunIds"))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        git_hub_actions_sync_result = cls(
            provider_name=provider_name,
            created_count=created_count,
            updated_count=updated_count,
            page_number=page_number,
            page_size=page_size,
            source_total_count=source_total_count,
            source_total_pages=source_total_pages,
            fetched_count=fetched_count,
            filtered_out_count=filtered_out_count,
            check_run_ids=check_run_ids,
            vessel_id=vessel_id,
            deployment_id=deployment_id,
        )

        git_hub_actions_sync_result.additional_properties = d
        return git_hub_actions_sync_result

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
