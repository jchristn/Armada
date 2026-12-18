from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.employee_template_source_enum import EmployeeTemplateSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.employee_captain_priority import EmployeeCaptainPriority


T = TypeVar("T", bound="EmployeeTemplate")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Title",
    "Duties",
    "PlannedDuties",
    "SuggestedSkills",
    "SuggestedRouting",
    "Source",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Description",
    "Category",
    "Instructions",
    "PromptTemplateName",
    "SuggestedEnvelope",
    "ReportsTo",
    "LibraryName",
    "CreatedByUserId",
)


@_attrs_define
class EmployeeTemplate:
    """
    Attributes:
        id (str):
        name (str):
        title (str):
        duties (list[DutyEnum]):
        planned_duties (list[str]):
        suggested_skills (list[str]):
        suggested_routing (list[EmployeeCaptainPriority]):
        source (EmployeeTemplateSourceEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        description (None | str | Unset):
        category (None | str | Unset):
        instructions (None | str | Unset):
        prompt_template_name (None | str | Unset):
        suggested_envelope (None | str | Unset):
        reports_to (None | str | Unset):
        library_name (None | str | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    name: str
    title: str
    duties: list[DutyEnum]
    planned_duties: list[str]
    suggested_skills: list[str]
    suggested_routing: list[EmployeeCaptainPriority]
    source: EmployeeTemplateSourceEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    instructions: None | str | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    suggested_envelope: None | str | Unset = UNSET
    reports_to: None | str | Unset = UNSET
    library_name: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        title = self.title

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.value
            duties.append(duties_item)

        planned_duties = self.planned_duties

        suggested_skills = self.suggested_skills

        suggested_routing = []
        for suggested_routing_item_data in self.suggested_routing:
            suggested_routing_item = suggested_routing_item_data.to_dict()
            suggested_routing.append(suggested_routing_item)

        source = self.source.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        suggested_envelope: None | str | Unset
        if isinstance(self.suggested_envelope, Unset):
            suggested_envelope = UNSET
        else:
            suggested_envelope = self.suggested_envelope

        reports_to: None | str | Unset
        if isinstance(self.reports_to, Unset):
            reports_to = UNSET
        else:
            reports_to = self.reports_to

        library_name: None | str | Unset
        if isinstance(self.library_name, Unset):
            library_name = UNSET
        else:
            library_name = self.library_name

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Title": title,
                "Duties": duties,
                "PlannedDuties": planned_duties,
                "SuggestedSkills": suggested_skills,
                "SuggestedRouting": suggested_routing,
                "Source": source,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if description is not UNSET:
            field_dict["Description"] = description
        if category is not UNSET:
            field_dict["Category"] = category
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if suggested_envelope is not UNSET:
            field_dict["SuggestedEnvelope"] = suggested_envelope
        if reports_to is not UNSET:
            field_dict["ReportsTo"] = reports_to
        if library_name is not UNSET:
            field_dict["LibraryName"] = library_name
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority import EmployeeCaptainPriority  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        title = d.pop("Title")

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = DutyEnum(duties_item_data)

            duties.append(duties_item)

        planned_duties = cast(list[str], d.pop("PlannedDuties"))

        suggested_skills = cast(list[str], d.pop("SuggestedSkills"))

        suggested_routing = []
        _suggested_routing = d.pop("SuggestedRouting")
        for suggested_routing_item_data in _suggested_routing:
            suggested_routing_item = EmployeeCaptainPriority.from_dict(suggested_routing_item_data)

            suggested_routing.append(suggested_routing_item)

        source = EmployeeTemplateSourceEnum(d.pop("Source"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_suggested_envelope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_envelope = _parse_suggested_envelope(d.pop("SuggestedEnvelope", UNSET))

        def _parse_reports_to(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reports_to = _parse_reports_to(d.pop("ReportsTo", UNSET))

        def _parse_library_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        library_name = _parse_library_name(d.pop("LibraryName", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        employee_template = cls(
            id=id,
            name=name,
            title=title,
            duties=duties,
            planned_duties=planned_duties,
            suggested_skills=suggested_skills,
            suggested_routing=suggested_routing,
            source=source,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            description=description,
            category=category,
            instructions=instructions,
            prompt_template_name=prompt_template_name,
            suggested_envelope=suggested_envelope,
            reports_to=reports_to,
            library_name=library_name,
            created_by_user_id=created_by_user_id,
        )

        employee_template.additional_properties = d
        return employee_template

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
